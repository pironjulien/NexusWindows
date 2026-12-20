for (const [id, mode] of [["none", "no filtering"], ["basic", "basic"]])
  document.getElementById(id).addEventListener("click", () => { document.getElementById("state").textContent = "Mode: " + mode; });
