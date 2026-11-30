# Playtest notes and known issues

**English** | [中文](PLAYTEST.zh-CN.md)

Problems found while playing. Add new ones at the top of the table, with a screenshot in `docs/playtest/` if you have one. When an issue is fixed, change its status to **Fixed in vX.Y.Z**.

| # | Found | Tested on | Where | What happened | Expected | Screenshot | Status |
|---|---|---|---|---|---|---|---|
| 1 | 2026-11-29, TongLin | v0.12.0 (local) | The room in the screenshot (a bridge Rick poses) | After Polly climbed up, **neither artist could be seen** on screen, and **Rick could not pose the bridge back**, so the room could not be continued. | Both artists stay in frame, and Rick can still pose the bridge (or undo brings the room back). | [01-bridge.png](playtest/01-bridge.png) | **Open.** Found on v0.12.0, so please check whether v0.13–v0.16 already fix it. |

## How to report

- **Where:** department and room (e.g. Rigging ▸ Spine).
- **Steps:** what each artist did, in order.
- **What happened** and **what you expected**.
- **Version:** the tag you were on (bottom of the CHANGELOG, or `git describe --tags`).
