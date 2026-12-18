"""Checks patch_run.py's changes to the arena's setup controller on a minimal copy of its shape."""
import os
import tempfile
import unittest

import patch_run


def tabs_setup(browser):
    return ('    def _%s_open_tabs_setup(self, urls_to_open):\n' % browser.split()[-1].lower()
            + '        host = self.vm_ip\n        port = 9222\n\n'
            + patch_run.CDP_ANCHOR % browser
            + '        for attempt in range(15):\n            pass\n\n')


SOURCE = ("import time\nimport requests\n\nclass SetupController:\n"
          + "".join('    def _s%d(self, payload, headers):\n'
                    '        requests.post(self.http_server + "/setup" + "/step%d", headers=headers, data=payload)\n\n'
                    % (i, i) for i in range(10))
          + patch_run.LAUNCH_ANCHOR + "        pass\n\n"
          + tabs_setup("Chrome") + tabs_setup("Microsoft Edge"))


class PatchSetupTests(unittest.TestCase):
    def patched(self, source):
        folder = tempfile.mkdtemp()
        path = os.path.join(folder, "setup.py")
        with open(path, "w", encoding="utf-8") as f:
            f.write(source)
        patch_run.patch_setup(path)
        with open(path, encoding="utf-8") as f:
            return f.read()

    def test_both_tabs_setups_wait_for_the_debugging_port_before_playwright(self):
        out = self.patched(SOURCE)
        compile(out, "setup.py", "exec")
        self.assertEqual(out.count(patch_run.CDP_WAIT), 2)
        for browser in ("Chrome", "Microsoft Edge"):
            anchor = patch_run.CDP_ANCHOR % browser
            self.assertLess(out.index(anchor), out.index(patch_run.CDP_WAIT, out.index(anchor)))
            self.assertLess(out.index(patch_run.CDP_WAIT, out.index(anchor)),
                            out.index("for attempt", out.index(anchor)))
        self.assertEqual(out.count("timeout=180"), 10)
        self.assertIn('"--no-first-run"]', out)

    def test_a_changed_tabs_setup_stops_the_run_instead_of_running_unpatched(self):
        with self.assertRaises(SystemExit):
            self.patched(SOURCE.replace("Connect to Microsoft Edge", "Connect to Edge"))


if __name__ == "__main__":
    unittest.main()
