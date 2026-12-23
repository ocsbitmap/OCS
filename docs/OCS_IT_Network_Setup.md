# IT Support Request — eFloor Online Cartoning API (UAT) Network Access

| | |
|---|---|
| **Date** | 22 December 2026 |
| **Requested by** | OCS / Cartoning line PC — `HARTALEGA` workstation (user: Hartalega, contact: ocs.bitmap@gmail.com) |
| **Priority** | High — blocks UAT acceptance testing of the L35 cartoning line integration |
| **Status** | Workaround in place (IP-based access works). Two network-side items requested below. |

---

## 1. Executive summary

The cartoning-line PC runs the **OCS application**, which must call the eFloor **Online Cartoning API (UAT)** to obtain carton labels (PPLA codes) and send line-clearance messages. Today the API is reachable **only by IP address** (`http://192.168.143.106:8081`); the server **name** `NGC-APPUAT06-V` cannot be resolved, and the PC initially could not even reach the OT DNS servers due to a default-route priority problem.

**Two actions are requested from IT:**

1. **Create the missing DNS A-record** `NGC-APPUAT06-V → 192.168.143.106` in the `ot-hartalega.local` zone.
2. **Fix the route-priority design** so plant-LAN (OT) traffic is preferred over Wi-Fi on dual-homed PCs — currently every such PC will silently send OT traffic out the office/Internet gateway.

The API itself is healthy and responding (proof in §6). No application-side changes are needed from IT.

## 2. Business impact

| Situation | Impact |
|---|---|
| Today (IP workaround) | UAT testing proceeds, but every line PC must hardcode an IP; a future UAT/production IP change breaks all clients silently |
| After DNS record | Standard hostname-based access; server can be moved/re-IPed without touching line PCs |
| Route-priority issue left unfixed | Any dual-homed PC (Wi-Fi + plant LAN) may fail OT connections unpredictably — hard to diagnose, will recur on every new line PC |

## 3. Systems involved

| Item | Value |
|---|---|
| Client PC | `HARTALEGA` workstation, three interfaces: **Ethernet (plant LAN)** `172.16.220.33/24` gw `172.16.220.254` · **Wi-Fi (office)** `10.197.254.168` gw `10.197.254.228` · **PLC direct link** `192.168.250.88` (Omron NX1P2 at `192.168.250.1`) |
| Target server | `NGC-APPUAT06-V` — eFloor Online Cartoning API (UAT), HTTP port **8081** |
| Working address | **`http://192.168.143.106:8081`** (confirmed reachable from the PC) |
| DNS servers | `172.16.201.12` (**NGC-SVR-OT001-V**), `172.16.201.20` (**NGC-SVR-OT014-V**) — AD DCs, zone `ot-hartalega.local` |
| Application | OCS cartoning test app (WinForms, repo: github.com/ocsbitmap/OCS) — token → SO details → carton label → line clearance flow |

## 4. Findings

### 4.1 DNS record for the UAT server does not exist

Both OT DNS servers were queried directly:

| Query | Server | Result |
|---|---|---|
| `NGC-APPUAT06-V` | 172.16.201.12 | Server failed |
| `NGC-APPUAT06-V.ot-hartalega.local` | 172.16.201.12 | **Non-existent domain** |
| `NGC-APPUAT06-V.ot-hartalega.local` | 172.16.201.20 | **Non-existent domain** |
| `NGC-APPUAT06-V.hartalega.local` | 172.16.201.12 | Non-existent domain |

The UAT VM was simply never registered in the OT DNS zone.

### 4.2 Route priority — OT traffic preferred the Wi-Fi default route

After the OT DNS servers (`172.16.201.12/.20`) were configured on the plant Ethernet adapter, they still did not answer. Root cause: Windows selects the route with the **lowest total metric** (RouteMetric + InterfaceMetric), and the Wi-Fi default route was winning for *all* off-subnet destinations:

| Interface | Default route via | RouteMetric | InterfaceMetric | **Total** | Result |
|---|---|---|---|---|---|
| Wi-Fi (`10.197.254.168`) | `10.197.254.228` | 0 | 50 | **50** | ← chosen for all off-subnet traffic |
| Ethernet plant LAN (`172.16.220.33/24`) | `172.16.220.254` | 256 | 25 | **281** | ignored |

The plant Ethernet only has an on-link `/24` route (`172.16.220.0/24`). Everything else — including `172.16.201.0/24` (OT DCs) — matched the Wi-Fi `/0` default route and left through the office/Internet gateway, where it was dropped. This is why DNS queries timed out even though the DNS addresses were configured correctly.

**Fix applied locally (this PC only):**

```text
route -p add 172.16.0.0 mask 255.255.0.0 172.16.220.254 metric 1
```

A `/16` route is **more specific** than the `/0` default, so Windows prefers it regardless of metrics: all `172.16.x.x` (OT) traffic now goes via the plant gateway, while Internet still uses Wi-Fi. Effect was immediate — both DNS DCs answered, and `192.168.143.106:8081` was confirmed open.

> Note: this is a per-PC band-aid. The same metric trap exists on every dual-homed line PC (metrics come from DHCP). The proper fix is network-side — see request #3.

### 4.3 `100.64.1.7` is not a usable address

The UAT address `100.64.1.7` falls in **RFC 6598 CGNAT space (100.64.0.0/10)**, used by overlay/VPN products (e.g. Tailscale). It is not routable from the plant LAN, no VPN client is installed on the PC, and installing one was declined. `192.168.143.106` is the correct, routable address and should be the one registered in DNS.

## 5. Requests to IT

| # | Request | Suggested owner | Reason |
|---|---|---|---|
| 1 | Create A-record **`NGC-APPUAT06-V → 192.168.143.106`** in zone `ot-hartalega.local` (both DCs replicate automatically) | DNS/AD team | Hostname-based access for all line PCs; survives future IP changes |
| 2 | Confirm **firewall policy** `172.16.220.0/24 → 192.168.143.106 TCP 8081` is sanctioned (currently passes) | Network/firewall team | Production traffic must not depend on an accidental hole |
| 3 | Fix **route priority network-wide**: set the plant Ethernet interface metric lower than Wi-Fi (DHCP/GPO), or push `172.16.0.0/16 via 172.16.220.254` via DHCP option 249/249-classless routes | Network team | Prevents silent OT-traffic-over-Wi-Fi failures on every dual-homed PC |
| 4 | Confirm the **production** API URL/credentials plan (production account will not use `dev-client`) | eFloor team | App must switch endpoints/credentials before go-live |

## 6. Verification evidence (run from the PC, 22 Dec 2026)

**API healthy (by IP):**

```text
POST http://192.168.143.106:8081/Auth/token        -> HTTP 200 (JWT, expiresIn 3600)
GET  http://192.168.143.106:8081/OnlineCartoning/ping
     Authorization: Bearer <token>                 -> HTTP 200 {"status":"ok","client":"dev-client"}
GET  .../OnlineCartoning/so-details?productionLine=L35&tier=RB&...
                                                   -> HTTP 200 (SO HNSOR0060035, item FG-TORO-0005)
```

**DNS record missing:**

```text
nslookup NGC-APPUAT06-V 172.16.201.12              -> Server failed
nslookup NGC-APPUAT06-V.ot-hartalega.local ...     -> Non-existent domain (both DNS servers)
```

**Route table before fix (default routes):**

```text
0.0.0.0/0   10.197.254.228   (Wi-Fi)     metric 50    <- won everything
0.0.0.0/0   172.16.220.254   (Ethernet)  metric 281
172.16.220.0/24  on-link    (Ethernet)
```

**After fix:**

```text
172.16.0.0/16   172.16.220.254   (Ethernet)  metric 1, persistent   <- added
```

**Connectivity checks used:**

```powershell
Test-NetConnection 172.16.201.12 -Port 53      # before: False / after: True
Test-NetConnection 192.168.143.106 -Port 8081  # True
nslookup NGC-APPUAT06-V 172.16.201.12          # record missing
```

## 7. Current workaround & rollback

- The OCS app uses `http://192.168.143.106:8081` directly (default in the UI).
- The persistent route added on this PC can be removed any time with:
  ```text
  route delete 172.16.0.0
  ```
  (or is superseded automatically once IT applies request #3).
- Once the A-record exists, the app default can switch back to `http://NGC-APPUAT06-V:8081` — a one-line change.

## 8. Appendix — related local changes (for awareness, no IT action)

| Change | Where | Reversible |
|---|---|---|
| Persistent route `172.16.0.0/16 → 172.16.220.254` | this PC, `route -p add` | yes (`route delete`) |
| OT DNS servers `172.16.201.12/.20` on Ethernet adapter | this PC, adapter settings | yes |
| App default Base URL + UAT dev credentials | OCS app (github.com/ocsbitmap/OCS, `CartoningTestForm.cs`) | yes |
