# Security Policy

## Supported Versions
Security fixes are provided for the latest minor/patch release of **BeamDeck**.

## Threat Model & Security Assumptions
BeamDeck is designed for **trusted local networks** (home Wi-Fi, classroom/meeting room Wi-Fi, or a personal mobile hotspot):
- Control commands (`next`, `prev`, mouse/laser movement, clicks) are authorized using a 128-bit random pairing token generated on Desktop startup.
- Anyone who scans the QR code or possesses the active pairing token on the same local network can control your presentation and cursor.
- Local HTTP (`5178`) is used by default for zero-warning browser & APK pairing on LANs; traffic on `http://`/`ws://` is unencrypted on the local network. Do **not** use BeamDeck on untrusted public Wi-Fi networks (see [docs/NETWORK_SECURITY.md](docs/NETWORK_SECURITY.md)).

## Reporting a Vulnerability
If you discover a security vulnerability, please **do not** open a public GitHub issue with exploit details.
Instead:
1. Use GitHub's **Private Vulnerability Reporting** ("Security" tab → "Report a vulnerability") on `https://github.com/Muaxacker/BeamDeck`, or
2. Contact the repository maintainer directly via GitHub.

Please include steps to reproduce, affected version, and potential impact. We will acknowledge reports and work on a fix promptly.
