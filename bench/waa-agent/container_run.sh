#!/bin/bash
# Runs inside the official arena container (windowsarena/winarena), started by waa.ps1.
# 1. starts the Windows VM and waits for the arena server (the arena's own entry_setup.sh);
# 2. installs NexusWindows in the VM and starts its bridge (deploy_vm.py);
# 3. runs the arena's own client loop (run.py, official max_steps) with the nexus-claude agent.
# Arguments: <tasks json, relative to /client> <model> <max steps> <result dir>
set -euo pipefail
tasks_json="$1"; model="$2"; max_steps="$3"; result_dir="$4"

cd /
# When this script ends, the container's QEMU is killed with it: Windows is first shut down cleanly (ACPI, the same
# signal the image sends on docker stop), or the run's disk is left dirty and a resumed run boots into Automatic Repair.
shutdown_vm() {
  pgrep -f qemu-system >/dev/null 2>&1 || return 0
  echo "[nexus] shutting the Windows VM down"
  # A forced shutdown first: after a full run, apps with unsaved documents hold an ACPI shutdown (full-normal,
  # 16/12/2026: "the VM did not shut down within 120 s"). Their documents are the run's leftovers, never kept.
  curl -s -m 20 -X POST http://20.20.20.21:5000/setup/execute -H 'Content-Type: application/json' \
    -d '{"command": "shutdown /s /f /t 0", "shell": true}' >/dev/null 2>&1 || true
  for _ in $(seq 1 180); do
    echo 'system_powerdown' | nc -q 1 -w 1 localhost 7100 >/dev/null 2>&1 || true
    sleep 1
    pgrep -f qemu-system >/dev/null 2>&1 || { echo "[nexus] VM shut down"; return 0; }
  done
  echo "[nexus] the VM did not shut down within 180 s"
}
trap shutdown_vm EXIT
trap 'exit 143' TERM INT HUP   # docker stop: the EXIT trap still runs

echo "[nexus] installing the Anthropic SDK in the client's Python"
pip install --quiet --disable-pip-version-check -r /nexus/requirements.txt

echo "[nexus] starting the Windows VM"
./entry_setup.sh

agent="${NEXUS_WAA_AGENT:-nexus-claude}"
if [ "$agent" = "navi-claude" ]; then
  # Control run: the arena's own Navi agent and its official client settings (Set-of-Marks "oss", a11y tree from
  # UIA, observation a11y_tree), only its model replaced; no NexusWindows in the VM, the bench observer only.
  echo "[nexus] control run: the arena's Navi agent, no NexusWindows; deploying the bench observer"
  python /nexus/deploy_vm.py --no-nexus --compare /nexus/compare.zip
  agent_args=(--agent_name navi-claude --som_origin oss --a11y_backend uia)
else
  echo "[nexus] deploying NexusWindows in the VM"
  python /nexus/deploy_vm.py --zip /nexus/NexusWindows-win-x64.zip --bridge /nexus/vm/nwbridge.py --compare /nexus/compare.zip
  agent_args=(--agent_name "$agent" --observation_type screenshot)   # nexus-claude, or nexus-replay (no model)
fi

cd /client
echo "[nexus] running the arena client: $tasks_json, $model, $max_steps steps"
# The client may stop early (the spending cap: BudgetExhausted): the summary is written all the same.
set +e
python /nexus/supervise.py --result-dir "$result_dir" -- python run.py "${agent_args[@]}" --model "$model" --max_steps "$max_steps" \
    --test_all_meta_path "$tasks_json" --result_dir "$result_dir" \
    --worker_id 0 --num_workers 1 --diff_lvl normal
client_exit=$?
set -e
echo "[nexus] client finished (exit $client_exit)"
python /nexus/summarize.py --result-dir "$result_dir" --tasks "$tasks_json" --model "$model"
exit $client_exit
