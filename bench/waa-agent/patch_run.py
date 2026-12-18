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
            max_steps=args.max_steps,
        )
    elif cfg_args["agent_name"] == "nexus-replay":  ''' + MARK + '''
        # Replay of a recorded run's NexusWindows calls, no model (bench/waa-agent/nexus_claude/replay.py).
        from mm_agents.nexus_claude.replay import ReplayAgent
        agent = ReplayAgent(vm_ip=args.emulator_ip, ledger_path=os.path.join(args.result_dir, "cost-ledger.jsonl"), max_steps=args.max_steps)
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
    if patched.count(LAUNCH_ANCHOR) != 1:
        sys.exit("setup.py changed: _launch_setup not found once")
    patched = patched.replace(LAUNCH_ANCHOR, LAUNCH_ANCHOR + LAUNCH_CODE)
    for browser in ("Chrome", "Microsoft Edge"):
        anchor = CDP_ANCHOR % browser
        if patched.count(anchor) != 1:
            sys.exit("setup.py changed: the %s tabs setup was not found once" % browser)
        patched = patched.replace(anchor, anchor + CDP_WAIT)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(SETUP_MARK + "\n" + patched)
    print("setup.py: %d setup requests get a 180 s timeout; Chrome's remote debugging gets its profile path" % count)


# Chrome 136 and later ignore --remote-debugging-port on the default profile folder ("User Data"): the arena's Chrome
# tasks launch `google-chrome --remote-debugging-port=1337` and their setups and judges then reach it over CDP (port 9222,
# socat), which answered 502 for 9 of the 17 Chrome tasks on 16-17/12/2026 (Chrome 159 in the golden image: nothing
# listened on 1337). The same profile is passed through a junction (deploy_vm.py creates it): Chrome accepts a folder
# that is not the default path, and the judges that read the profile's files (Preferences, History, Bookmarks) under
# "User Data" read the same files. With that folder, the first start of a run (fresh copy of the golden image) opened
# Chrome's « Sign in to Chrome » window (chrome://intro) beside the task's window (lab of 18/12/2026): the tabs setup
# then hung after its first tab until supervise.py restarted the client 20 min later (7 stalls on 17-18/12), and in 1 to
# 3 Chrome tasks out of 17 the task's window was disabled from the agent's first look. --no-first-run skips it.
CHROME_PROFILE = r"C:\Users\Docker\ChromeDebugProfile"
# The tabs setups connect Playwright as soon as the browser is launched; on the first browser start after the VM boots
# the port answers 502 for a few seconds and each failed attempt starts Playwright again (652 such lines in the chain of
# 17-18/12/2026). The setup now waits for the port's /json/version to answer 200 (2 min at most, then the arena's own
# attempts as before), so its first attempt finds the browser listening.
CDP_ANCHOR = '''        remote_debugging_url = f"http://{host}:{port}"
        logger.info("Connect to %s @: %%s", remote_debugging_url)
'''
CDP_WAIT = '''        for _ in range(60):  # the debugging port answers before Playwright connects (patch_run.py)
            try:
                if requests.get(remote_debugging_url + "/json/version", timeout=5).status_code == 200:
                    break
            except requests.exceptions.RequestException:
                pass
            time.sleep(2)
'''
LAUNCH_ANCHOR = '''    def _launch_setup(self, command: Union[str, List[str]], shell: bool = False):
        if not command:
            raise Exception("Empty command to launch.")
'''
LAUNCH_CODE = '''        if isinstance(command, list) and command and command[0] == "google-chrome" and \\
                any(str(a).startswith("--remote-debugging-port") for a in command) and \\
                not any(str(a).startswith("--user-data-dir") for a in command):
            command = list(command) + [r"--user-data-dir=''' + CHROME_PROFILE + '''", "--no-first-run"]  # Chrome 136+ (patch_run.py)
'''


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
