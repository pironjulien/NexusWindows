#!/bin/bash
# Runs inside the official arena container (windowsarena/winarena), started by waa.ps1.
# 1. starts the Windows VM and waits for the arena server (the arena's own entry_setup.sh);
# 2. installs NexusWindows in the VM and starts its bridge (deploy_vm.py);
# 3. runs the arena's own client loop (run.py, official max_steps) with the nexus-claude agent.
# Arguments: <tasks json, relative to /client> <model> <max steps> <result dir>
set -euo pipefail
tasks_json="$1"; model="$2"; max_steps="$3"; result_dir="$4"

cd /
echo "[nexus] installing the Anthropic SDK in the client's Python"
pip install --quiet --disable-pip-version-check -r /nexus/requirements.txt

echo "[nexus] starting the Windows VM"
./entry_setup.sh

echo "[nexus] deploying NexusWindows in the VM"
python /nexus/deploy_vm.py --zip /nexus/NexusWindows-win-x64.zip --bridge /nexus/vm/nwbridge.py --compare /nexus/compare.zip

cd /client
echo "[nexus] running the arena client: $tasks_json, $model, $max_steps steps"
python /nexus/supervise.py --result-dir "$result_dir" -- python run.py --agent_name nexus-claude --model "$model" --max_steps "$max_steps" \
    --observation_type screenshot --test_all_meta_path "$tasks_json" --result_dir "$result_dir" \
    --worker_id 0 --num_workers 1 --diff_lvl normal
echo "[nexus] client finished"
python /nexus/summarize.py --result-dir "$result_dir" --tasks "$tasks_json" --model "$model"
