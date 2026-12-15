# SoundHop | Start here

Read README.md, docs/STATE.md, docs/DECISIONS.md and the last 8 commits before editing.
The user speaks Vietnamese. SoundHop belongs to dangbinhduongwork-ai. The product goal is to hear Windows audio through a Bluetooth headset paired with an iPhone on the same trusted LAN. There is no PC Bluetooth radio. No iOS install, developer account, cloud or admin service should be required to listen.

## Working agreement

- Inspect git status, remote and branch. Keep unrelated changes intact. The parent directory is outside this project. Never import competitors’ binaries, personal settings, tokens, live QR codes or machine addresses.
- Implement one coherent change at a time. Run the relevant tests and git diff --check. Commit every small change separately. Push each commit to origin without force. If offline, preserve history and record the pending sync in the handoff. Confirm the remote commit before reporting success.
- Keep docs/STATE.md current after meaningful milestones. Include verified facts, blocked checks, next steps, repro commands and any new assumptions. Record architecture changes in docs/DECISIONS.md. Update README.md and docs/HUONG-DAN.html for user-visible changes.
- Never stream on startup, silently change firewall policy, persist audio or expose it to the public internet. Auth, origin checks, bounded queues and cancellation belong in every transport.
- Release gates and commands live in docs/STATE.md. Browser loopback is not proof of iPhone playback. Keep unverified hardware items explicit.
