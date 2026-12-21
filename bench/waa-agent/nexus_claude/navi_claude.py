"""Control run: the arena's own reference agent (Navi) with the same Claude model, without NexusWindows.

Navi is unchanged: its prompts, its Set-of-Marks screen parsing (the official default, som_origin "oss":
GroundingDINO + Tesseract on the screenshot, with the a11y tree), its memory, and its actions: pyautogui code run by
the arena server, the real mouse and keyboard of the VM. Only the model behind its planner changes: ClaudeVision
answers the planner's process_images() calls with the Messages API, as the arena's GPT-4V wrappers do with OpenAI.

Same as the nexus-claude agent: the model and effort (claude-opus-5-6, adaptive thinking, effort from the
environment), the server-side fallback, the ledger and its hard cap, and the bench observer's 3 axes (measured from
each action's execution to the next observation). Navi's sampling temperature is not sent: Opus 5.5 and 5.6 do not accept it.
"""
import base64
import datetime
import io
import json
import logging
import os

import anthropic

from mm_agents.navi.agent import NaviAgent
from mm_agents.nexus_claude.agent import (BudgetExhausted, FALLBACK_CEILING, Watcher, _price, close_leftovers)
from mm_agents.nexus_claude.run_stop import api_refusal, check_stop_file, stop_run

logger = logging.getLogger("desktopenv.agent.navi_claude")

# Navi asks for 4096 tokens of answer; adaptive thinking is counted in max_tokens, so the answer gets room after it.
MIN_MAX_TOKENS = 16000
IMAGE_TOKENS = 1700   # an image the API scales to its limit (1920x1200 screenshots), for the cap's worst case


class ClaudeVision:
    """The planner's model: same signature as gpt4v_oai.GPT4VisionOAI.process_images."""

    def __init__(self, model, effort, ledger_path, budget_usd):
        self.model = model
        self.effort = effort
        self.ledger_path = ledger_path
        self.budget_usd = budget_usd
        self.client = anthropic.Anthropic(max_retries=6, timeout=600)
        self.task = {"domain": None, "id": None}
        self.step = 0
        self.task_cost = 0.0

    def _spent(self):
        total = 0.0
        if os.path.exists(self.ledger_path):
            with open(self.ledger_path, encoding="utf-8") as f:
                for line in f:
                    try:
                        total += json.loads(line).get("cost_usd", 0.0)
                    except ValueError:
                        pass
        return total

    @staticmethod
    def _image_block(image):
        if isinstance(image, str):
            with open(image, "rb") as f:
                data, media = f.read(), "image/png" if image.lower().endswith(".png") else "image/jpeg"
        else:
            buffer = io.BytesIO()
            if image.mode != "RGB":
                image = image.convert("RGB")
            image.save(buffer, format="PNG")   # lossless: the marks' numbers stay sharp
            data, media = buffer.getvalue(), "image/png"
        return {"type": "image", "source": {"type": "base64", "media_type": media,
                                            "data": base64.b64encode(data).decode("ascii")}}

    def process_images(self, system_prompt, question, images, detail="auto", max_tokens=300, temperature=1.0,
                       only_text=True, format="JPEG"):
        if not isinstance(images, list):
            images = [images]
        content = [{"type": "text", "text": question}] + [self._image_block(i) for i in images]
        max_tokens = max(max_tokens, MIN_MAX_TOKENS)
        if self.budget_usd > 0:
            price_in, price_out = FALLBACK_CEILING
            approx_input = (len(system_prompt or "") + len(question)) / 3.0 + IMAGE_TOKENS * len(images) + 2000
            worst = (approx_input * 1.25 * price_in + max_tokens * price_out) / 1e6
            spent = self._spent()
            if spent + worst > self.budget_usd:
                raise stop_run(self.ledger_path, "budget", "Budget cap reached: %.2f $ spent of %.2f $" % (spent, self.budget_usd), BudgetExhausted)
        try:
            response = self.client.beta.messages.create(
                model=self.model,
                max_tokens=max_tokens,
                system=system_prompt or "You are a helpful assistant.",
                messages=[{"role": "user", "content": content}],
                thinking={"type": "adaptive"},
                output_config={"effort": self.effort},
                betas=["server-side-fallback-2026-07-01"],
                fallbacks="default",
            )
        except anthropic.APIStatusError as e:
            refusal = api_refusal(e)
            if refusal:
                raise stop_run(self.ledger_path, "api", refusal) from e
            raise
        cost, fallback = _price(self.model, response)
        self.task_cost += cost
        entry = {
            "time": datetime.datetime.now().isoformat(timespec="seconds"),
            "domain": self.task["domain"], "task": self.task["id"], "step": self.step,
            "model": self.model, "served_by": getattr(response, "model", self.model), "fallback": fallback,
            "effort": self.effort, "stop_reason": response.stop_reason, "cost_usd": round(cost, 6),
            "images": len(images), "usage": response.usage.model_dump(exclude_none=True),
        }
        os.makedirs(os.path.dirname(os.path.abspath(self.ledger_path)), exist_ok=True)
        with open(self.ledger_path, "a", encoding="utf-8") as f:
            f.write(json.dumps(entry) + "\n")
        text = "\n".join(b.text for b in response.content if getattr(b, "type", None) == "text")
        if response.stop_reason == "refusal" and not text:
            text = "The request was declined."
        return text if only_text else response


class NaviClaudeAgent(NaviAgent):
    """Navi as the arena ships it, its planner answered by ClaudeVision, measured like nexus-claude."""

    def __init__(self, model="claude-opus-5-6", effort="medium", vm_ip="20.20.20.21", budget_usd=None,
                 ledger_path=None, watch_port=5056, som_config=None, som_origin="oss", temperature=1.0):
        budget = float(budget_usd if budget_usd is not None else os.environ.get("NEXUS_WAA_BUDGET_USD", "0"))
        self.vision = ClaudeVision(model, effort, ledger_path or "./results/cost-ledger.jsonl", budget)
        # server "oai" builds an OpenAI client: the planner is built with it, then its model is replaced.
        os.environ.setdefault("OPENAI_API_KEY", "unused-by-the-control-run")
        super().__init__(server="oai", model=model, som_config=som_config, som_origin=som_origin,
                         temperature=temperature)
        self.gpt4v_planner.gpt4v = self.vision
        self.watch = Watcher(vm_ip, watch_port)
        self.task_dir = None
        self.measuring = False
        self._reset_task()

    def begin_task(self, domain, example_id, result_dir):
        check_stop_file(self.vision.ledger_path)
        self.vision.task = {"domain": domain, "id": example_id}
        self.task_dir = result_dir
        close_leftovers(self.watch.ip)

    def _reset_task(self):
        self.vision.step = 0
        self.vision.task_cost = 0.0
        self.finish_status = None
        self.intrusion = {"measured": True, "injectedMouseEvents": 0, "injectedKeyEvents": 0, "cursorMoved": 0,
                          "foregroundHeld": 0, "foregroundEvents": 0, "steps": 0, "heldBy": [],
                          "launch": {"injectedMouseEvents": 0, "injectedKeyEvents": 0, "cursorMoved": 0,
                                     "foregroundHeld": 0, "foregroundEvents": 0, "calls": 0, "heldBy": []}}

    def reset(self):
        self._end_measure()
        super().reset()
        self._reset_task()

    def _end_measure(self):
        if not self.measuring:
            return None
        self.measuring = False
        m = self.watch.end()
        i = self.intrusion
        if not m.get("ok"):
            i["measured"] = False
            return m
        i["steps"] += 1
        i["injectedMouseEvents"] += m.get("injectedMouseEvents", 0)
        i["injectedKeyEvents"] += m.get("injectedKeyEvents", 0)
        if m.get("maxCursorDistance", 0) > 0 or not m.get("cursorBackAtPark", True):
            i["cursorMoved"] += 1
        away = list(m.get("sampledAway") or [])
        if not m.get("foregroundKept", True):
            away.append("kept at the end: " + str(m.get("foregroundAtEnd")))
        i["foregroundHeld"] += len(away)
        i["heldBy"].extend(away[:5])
        i["foregroundEvents"] += len(m.get("foregroundChanges") or [])
        return m

    def predict(self, instruction, obs):
        # The previous step's actions ran between the last predict and this one: that span is the measure.
        m = self._end_measure()
        self.vision.step += 1
        response, actions, logs, update = super().predict(instruction, obs)
        if actions in (["DONE"], ["FAIL"]):
            self.finish_status = "done" if actions == ["DONE"] else "infeasible"
        elif actions:
            begun = self.watch.begin()
            self.measuring = bool(begun.get("ok"))
            if not self.measuring:
                self.intrusion["measured"] = False
        self._transcript({"step": self.vision.step, "actions": actions, "text": [response] if response else [],
                          "logs": {"step": self.vision.step, "finish": self.finish_status,
                                   "observed_previous": _brief(m)}})
        return response, actions, logs, update

    def _transcript(self, record):
        if not self.task_dir:
            return
        record["time"] = datetime.datetime.now().isoformat(timespec="seconds")
        record["task_cost_usd"] = round(self.vision.task_cost, 5)
        record["task_intrusion"] = dict(self.intrusion)
        with open(os.path.join(self.task_dir, "nexus-transcript.jsonl"), "a", encoding="utf-8") as f:
            f.write(json.dumps(record, ensure_ascii=False, default=str) + "\n")


def _brief(m):
    if not m or not m.get("ok"):
        return None
    return {"mouse": m.get("injectedMouseEvents"), "keys": m.get("injectedKeyEvents"),
            "cursor": m.get("maxCursorDistance"), "away": (m.get("sampledAway") or [])[:3],
            "kept": m.get("foregroundKept")}
