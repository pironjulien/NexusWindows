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
'''

TASK_ANCHOR = '''            # example start running
            try:
'''
TASK_CODE = '''            if hasattr(agent, "begin_task"):  ''' + MARK + '''
                agent.begin_task(domain, example_id, example_result_dir)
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
    main(sys.argv[1])
