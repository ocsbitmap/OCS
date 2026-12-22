# IT Support Request — eFloor Online Cartoning API (UAT) Network Access

**Date:** 22 December 2026
**Requested by:** OCS / Cartoning line PC — `HARTALEGA` workstation (user: Hartalega, contact: ocs.bitmap@gmail.com)
**Purpose:** Production PC for the L35 cartoning line must reliably reach the eFloor **Online Cartoning API (UAT)**. Connectivity currently works by IP only; a DNS record and a routing confirmation are requested.

---

## 1. Systems involved

| Item | Value |
|---|---|
| Client PC | Plant LAN `172.16.220.33/24`, gateway `172.16.220.254` (Realtek Ethernet). Also Wi-Fi `10.197.254.168` and direct PLC link `192.168.250.88` |
| Target server | `NGC-APPUAT06-V` — eFloor Online Cartoning API (UAT) |
| Working address | **`http://192.168.143.106:8081`** (confirmed reachable from the PC) |
| DNS servers in use | `172.16.201.12` (NGC-SVR-OT001-V), `172.16.201.20` (NGC-SVR-OT014-V) — zone `ot-hartalega.local` |

## 2. What was found

1. **DNS record missing.** No A-record exists for the UAT server on either OT DNS server:
   - `NGC-APPUAT06-V` → *Server failed*
   - `NGC-APPUAT06-V.ot-hartalega.local` → **Non-existent domain** (both DCs)
2. **Routing issue (fixed locally).** The PC could not reach the OT DNS servers `172.16.201.x` at all: the Wi-Fi default route had a lower metric than the plant Ethernet, so `172.16.201.x` traffic left via the Wi-Fi gateway and was dropped.
   - **Applied on the PC:** persistent static route `172.16.0.0/16 → 172.16.220.254 (metric 1)`. After this, the DNS servers respond.
3. **`100.64.1.7` (CGNAT/Tailscale-range IP)** was offered as the server address but is **not routable** from the plant LAN and no VPN client is installed (installation was declined). `192.168.143.106` is the correct reachable address.

## 3. What is requested from IT

| # | Request | Reason |
|---|---|---|
| 1 | **Create A-record `NGC-APPUAT06-V → 192.168.143.106`** in the `ot-hartalega.local` zone on NGC-SVR-OT001-V / NGC-SVR-OT014-V | So the API URL works by name on all line PCs, not just by IP |
| 2 | **Confirm routing/firewall** from `172.16.220.0/24` to `192.168.143.106` TCP **8081** is officially allowed | Currently works, but should be sanctioned for production |
| 3 | **Confirm the static route** `172.16.0.0/16 via 172.16.220.254` on this PC is the intended path to `172.16.201.x` servers — or advise the correct DNS for our subnet | We added it locally to reach OT DNS; want to align with network design |
| 4 | (Optional) Confirm whether the UAT API will move to a **production URL/credentials** and what the production access path will be | App currently uses UAT `dev-client` account |

## 4. Verification evidence (run from the PC, 22 Dec 2026)

```text
POST http://192.168.143.106:8081/Auth/token        -> HTTP 200 (JWT, expiresIn 3600)
GET  http://192.168.143.106:8081/OnlineCartoning/ping
     Authorization: Bearer <token>                 -> HTTP 200 {"status":"ok","client":"dev-client"}
GET  .../OnlineCartoning/so-details?productionLine=L35&tier=RB&...
                                                   -> HTTP 200 (SO HNSOR0060035, item FG-TORO-0005)

nslookup NGC-APPUAT06-V 172.16.201.12             -> Server failed
nslookup NGC-APPUAT06-V.ot-hartalega.local ...    -> Non-existent domain (both DNS servers)
```

## 5. Current workaround

The application uses the IP address `192.168.143.106:8081` directly (set as default in the OCS cartoning test app). Once the A-record exists, the URL can switch back to `http://NGC-APPUAT06-V:8081`.
