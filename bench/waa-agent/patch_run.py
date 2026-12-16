"""Registers the nexus-claude agent in WindowsAgentArena's client/run.py (pinned commit, see waa.ps1).

Two insertions, nothing else changes in the arena's loop, tasks, evaluators or step limit:
- the agent choice `--agent_name nexus-claude` (model from --model, effort and budget from the environment);
- a call to agent.begin_task(domain, example_id, example_result_dir) before each task, so the agent's ledger and
  transcript name the task.
Idempotent; fails loudly if run.py no longer has the expected anchors.

    python patch_run.py <WindowsAgentArena>/src/win-arena-container/client/run.py
"""
import sys

MARK = "# nexus-claude (bench/waa-agent/patch_run.py)"

AGENT_ANCHOR = '''    elif cfg_args["agent_name"] == "claude":'''
AGENT_CODE = '''    elif cfg_args["agent_name"] == "nexus-claude":  ''' + MARK + '''
        from mm_agents.nexus_claude.agent import NexusClaudeAgent
        agent = NexusClaudeAgent(
            model=args.model,
            effort=os.environ.get("NEXUS_WAA_EFFORT", "medium"),
            vm_ip=args.emulator_ip,
            ledger_path=os.path.join(args.result_dir, "cost-ledger.jsonl"),
        )
    elif cfg_args["agent_name"] == "navi-claude":  ''' + MARK + '''
        # Control run: the arena's Navi exactly as built for "navi" above, its planner answered by the same Claude.
        from mm_agents.nexus_claude.navi_claude import NaviClaudeAgent
        if args.som_origin in ["oss", "mixed-oss"]:
            som_config = {"pipeline": ["webparse", "groundingdino", "ocr"], "groundingdino": {"prompts": ["icon", "image"]},
                          "ocr": {"class_name": "TesseractOCR"}, "webparse": {"cdp_url": f"http://{args.emulator_ip}:9222"}}
        else:
            som_config = None
        agent = NaviClaudeAgent(
            model=args.model,
            effort=os.environ.get("NEXUS_WAA_EFFORT", "medium"),
            vm_ip=args.emulator_ip,
            ledger_path=os.path.join(args.result_dir, "cost-ledger.jsonl"),
            som_config=som_config,
            som_origin=args.som_origin,
            temperature=args.temperature,
        )
'''

TASK_ANCHOR = '''            # example start running
            try:
'''
TASK_CODE = '''            if hasattr(agent, "begin_task"):  ''' + MARK + '''
                agent.begin_task(domain, example_id, example_result_dir)
'''


SETUP_MARK = "# timeouts (bench/waa-agent/patch_run.py)"


def patch_setup(path):
    """The arena's setup controller posts to the VM's server without timeouts. Rehearsals r5 and r8 (16/12/2026):
    the notepad evaluator's postconfig /setup/open_file never answered (the server's os.startfile hung) and the whole
    run stopped there. Each request now gets 180 s (the server's own /execute gives a command 120 s); a request that
    times out is logged and the evaluation goes on, as for any other request error the controller already catches."""
    import re
    with open(path, encoding="utf-8") as f:
        source = f.read()
    if SETUP_MARK in source:
        print("setup.py already patched")
        return
    patched, count = re.subn(r'(requests\.post\(self\.http_server \+ "/setup" \+ "/\w+", headers=headers, data=(?:payload|form))\)',
                             r'\1, timeout=180)', source)
    if count < 10:
        sys.exit("setup.py changed: only %d setup requests found" % count)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(SETUP_MARK + "\n" + patched)
    print("setup.py: %d setup requests get a 180 s timeout" % count)


def main(path):
    with open(path, encoding="utf-8") as f:
        source = f.read()
    if MARK in source:
        print("run.py already patched")
        return
    for anchor in (AGENT_ANCHOR, TASK_ANCHOR):
        if source.count(anchor) != 1:
            sys.exit("run.py changed: anchor not found once: %r" % anchor)
    source = source.replace(AGENT_ANCHOR, AGENT_CODE + AGENT_ANCHOR)
    source = source.replace(TASK_ANCHOR, TASK_CODE + TASK_ANCHOR)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(source)
    print("run.py patched for nexus-claude")


if __name__ == "__main__":
    if sys.argv[1].endswith("setup.py"):
        patch_setup(sys.argv[1])
    else:
        main(sys.argv[1])
