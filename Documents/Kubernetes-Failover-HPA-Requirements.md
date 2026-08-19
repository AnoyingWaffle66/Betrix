# Betrix Kubernetes Failover and Horizontal Pod Autoscaling

**Requirements Document**

| Field | Value |
| --- | --- |
| Product | Betrix |
| Feature | Kubernetes support for system failover and Horizontal Pod Autoscaling (HPA) |
| Document version | 2.0 |
| Status | Proposed — Sprint baseline (capacity-adjusted) |
| Sprint length | 3 weeks |
| Available time | **~24 hours total (~8 hours per week)** |
| Planned core effort | 24 hours (6 hours learning + 18 hours build/demo) |
| Planned stretch effort | 8 hours (not committed; only if core is already proven) |
| Author skill baseline | Kubernetes beginner (no prior cluster experience assumed) |
| Primary personas | Player, Admin, Operator |
| Related current runtime | Docker Compose (`compose.yml`) + Nginx reverse proxy |

This document is the acceptance contract for the sprint. Work is complete only when every **core** requirement can be shown with the evidence in [Sprint Proof / Definition of Done](#sprint-proof--definition-of-done).

**Capacity change from v1.0:** The previous draft assumed 54 hours. That was too large. This version is built for **24 hours**, including time to learn Kubernetes. Anything that required application rewrites, Ingress, multi-node failover, database replication, or an automated test harness has been moved to stretch or exclusions.

---

## Executive Summary

Betrix is a friendly, virtual-only betting platform for local games. Players sign in, join events, and place bets. Admins create events and settle games. Today the whole system runs on one machine with Docker Compose. If the User Service container dies, players wait for a manual restart. If many people hit the API at once, Compose does not add extra copies of that service.

This sprint puts Betrix on a small local Kubernetes cluster so two things become true, without changing how betting works. First, **failover**: more than one copy of User Service will run, so if one copy dies, Kubernetes keeps the other copy in service and starts a replacement. Second, **autoscaling**: if User Service CPU stays high, Kubernetes will add copies (up to a small cap) and later remove them when load drops.

The developer starting this sprint does not already know Kubernetes. Six of the twenty-four hours are reserved to learn the pieces actually used here (cluster, Pod, Deployment, Service, probe, HPA) before building them. The rest of the time is a lab-sized port of the existing Compose stack: same container images, same Nginx router, same internal host names. Players and admins should still sign in through the same URLs they use on Compose (`localhost` via port-forward), not through a new cloud product.

---

## Current System Context (what we are porting)

| Workload | Role today | Compose DNS name | Port |
| --- | --- | --- | --- |
| User Front End | Player UI | `userfrontend` | 8080 |
| Admin Front End | Admin UI | `adminfrontend` | 8081 |
| User Service | Player API | `userservice` | 8080 |
| Admin Service | Admin API | `adminservice` | 8080 |
| Placement Game Service | Placement-game engine | `placementgameservice` | 8080 |
| Payout Service | Payout worker (HTTP + ZeroMQ) | `payoutservice` | 5000 / 3000 |
| Registry Service | In-memory game registry | `registryservice` | 5000 |
| MySQL | Users/roles | `mysql` | 3306 |
| MongoDB | Events and balances | `mongodb` | 27017 |
| Redis | Live bet data | `redis` | 6379 |
| Nginx | Routes `/user/` and `/admin/` | `nginx` | 80 |

**Design choice that keeps this sprint to 24 hours:** Kubernetes Service names will be **exactly** those Compose DNS names (`userservice`, `mysql`, `redis`, and so on). Application code already calls those hosts. Core work does **not** refactor C# or Node to add new environment variables.

Front ends already call `http://localhost:80/user` and `http://localhost:80/admin`. Core access is `kubectl port-forward` of Nginx to host port 80 (and the two front ends to 8080/8081). That avoids Ingress and avoids rebuilding Next.js with new public URLs.

---

## Assumptions, Constraints, and Sprint Planning Basis

1. One developer, **24 hours** over three weeks (~8 hours/week). Estimates below include learning, typing YAML, debugging `ImagePullBackOff` / `CrashLoopBackOff`, and the demo.
2. The developer is new to Kubernetes. **CR-01 is mandatory billed time**, not optional reading.
3. Target is a **single-node kind** cluster on the existing Linux Docker setup. Not EKS/GKE/AKS.
4. Docker Compose remains the normal day-to-day run path. Kubernetes is an additional demo path.
5. No betting, auth, or UI feature work.
6. Images come from existing Dockerfiles. kind cannot pull `betrix/*` from Docker Hub; images must be built locally and loaded into kind.
7. Secrets are created on the machine from existing `.env` files and are never committed.
8. Proof is a **written demo checklist** with recorded commands and output, not a CI script.
9. Databases in core use emptyDir (or default container storage). **Restarting a database pod may lose data.** That is accepted and disclosed so PVC/StatefulSet work does not consume the sprint.
10. Registry, Payout, and Placement Game stay at **one replica**. Their current code (in-memory registry, ZeroMQ bind, unique register name) cannot be scaled without a rewrite, which is out of budget.

---

## Time Budget (must sum to 24 hours)

| Week | Hours | What the week is for |
| --- | --- | --- |
| 1 | 8 | Learn Kubernetes basics (4 h) + create kind cluster and start YAML layout (4 h) |
| 2 | 8 | Finish deploying the Compose-equivalent stack, Secrets, probes, CPU requests (8 h) |
| 3 | 8 | Learn HPA (2 h) + User Service failover + HPA demo + write-up (6 h) |

| Bucket | Hours |
| --- | --- |
| Learning (CR-01) | 6.0 |
| Build and demo (CR-02 through CR-09) | 18.0 |
| **Core total** | **24.0** |
| Stretch | 0 unless core proof is already done |

If Week 2 is slipping, **do not skip learning**. Cut order: extra README polish, then deploying Admin Front End last, then Admin Service last. **Never cut User Service, Nginx, MySQL, Secrets, two User Service replicas, or HPA.** Without those, the feature name is not met.

---

## Requirements List

Each requirement has a unique ID, priority, risk, and task-level hour estimates.

- **Priority:** Must = sprint fails without it; Should = still core, finish after Must; Could = stretch only.
- **Risk:** chance it overruns the hours next to it.

### Core System Requirements

These must be finished for the product to make sense. **Total: 24.0 hours.**

| ID | User Story / Requirement | Description, tasks, estimates, priority, risk |
| --- | --- | --- |
| CR-01 | Learn the Kubernetes pieces this sprint uses | The developer can explain, in their own notes, what a Pod, Deployment, Service, Namespace, probe, Secret, and HPA are, and can use `kubectl get/describe/logs/delete` without a cheat sheet open for every command. Learning is **scoped to this lab**, not the whole CNCF landscape. Required notes file: `Documents/Kubernetes-Learning-Notes.md` (bullet notes + commands that were actually run). <br><br>**Assigned materials (do not substitute a random 20-hour course):** <br>1. Kubernetes Basics modules 1–4 (cluster, Pods, Deployments, Services): https://kubernetes.io/docs/tutorials/kubernetes-basics/ — **2.5 h** <br>2. kind quick start: create/delete cluster, load an image: https://kind.sigs.k8s.io/docs/user/quick-start/ — **1.0 h** <br>3. Configure liveness/readiness probes: https://kubernetes.io/docs/tasks/configure-pod-container/configure-liveness-readiness-startup-probes/ — **0.5 h** <br>4. Resource requests and HPA walkthrough: https://kubernetes.io/docs/tasks/run-application/horizontal-pod-autoscale-walkthrough/ — **1.5 h** <br>5. `kubectl` survival commands (`apply`, `get`, `describe`, `logs`, `port-forward`, `top`, `delete pod`) practiced against the kind cluster — **0.5 h** <br><br>Schedule: items 1–2 and 5 in Week 1 (4.0 h). Item 3 in Week 2 (0.5 h, counted here). Item 4 in Week 3 (1.5 h). <br><br>**Priority:** Must &nbsp; **Risk:** Medium (learning always expands; stop at these five items) <br>**Estimate:** 6.0 h |
| CR-02 | Create a local kind cluster named `betrix` | An Operator can create and delete one kind cluster for this project. Single node (control-plane only). Kubernetes node image version is **pinned** in `k8s/kind/cluster.yaml` (do not use floating `latest`). No extra worker nodes, no Ingress controller. <br><br>**Priority:** Must &nbsp; **Risk:** Low <br><br>- Task: Write `k8s/kind/cluster.yaml` and document `kind create cluster --name betrix --config k8s/kind/cluster.yaml` — **0.5 h** <br>- Task: Prove `kubectl get nodes` shows 1 Ready node; document `kind delete cluster --name betrix` — **0.5 h** <br>**Estimate:** 1.0 h |
| CR-03 | Keep Kubernetes files in one folder | An Operator can apply the lab from `k8s/`. Layout is **flat on purpose** (no Kustomize overlays, no Helm): `k8s/namespace.yaml`, `k8s/kind/cluster.yaml`, one YAML file per workload (for example `k8s/userservice.yaml` containing Deployment + Service), `k8s/hpa-userservice.yaml`. `kubectl apply -f k8s/` must be valid except Secrets (created by command). <br><br>**Priority:** Must &nbsp; **Risk:** Low <br><br>- Task: Create namespace `betrix` and the folder skeleton — **0.5 h** <br>**Estimate:** 0.5 h |
| CR-04 | Run the Compose stack as Kubernetes Deployments and Services | An Operator can start the same logical system on kind: MySQL, MongoDB, Redis, Registry, Payout, Placement Game, User Service, Admin Service, both front ends, and Nginx. Each app Deployment uses the existing image name (`betrix/user-service:latest`, and so on). Each Service **name equals the Compose hostname** the code already uses (`mysql`, `mongodb`, `redis`, `userservice`, `adminservice`, `placementgameservice`, `payoutservice`, `registryservice`, `userfrontend`, `adminfrontend`, `nginx`). Payout Service exposes ports 5000 and 3000. Nginx mounts the existing `Nginx/nginx.conf` via ConfigMap. Replica counts in core: User Service **2**; every other workload **1**. `imagePullPolicy: IfNotPresent`. Images are built with existing Dockerfiles and loaded with `kind load docker-image ... --name betrix`. Database memory requests must be **small enough to schedule on one kind node** (MySQL request 256Mi limit 1Gi; Mongo 256Mi/1Gi; Redis 64Mi/256Mi). Do not copy Compose’s 6G/4G limits. <br><br>**Priority:** Must &nbsp; **Risk:** High (first-time YAML + image load + env wiring) <br><br>- Task: Database Deployments + Services (mysql, mongodb, redis) and MySQL init ConfigMap from `Databases/MySQL/MysqlInit.sql` — **2.0 h** <br>- Task: Seven app Deployments + Services including Payout dual port — **2.5 h** <br>- Task: Nginx Deployment + Service + ConfigMap from current `nginx.conf` — **0.5 h** <br>- Task: Build required images and `kind load`; wait until pods are Running or document the specific CrashLoop cause — **1.5 h** <br>**Estimate:** 6.5 h |
| CR-05 | Inject Secrets from existing `.env` files | An Operator can create Kubernetes Secrets in namespace `betrix` from the repo’s gitignored `.env` files (`kubectl create secret generic ... --from-env-file`) and wire those keys into the Deployments that already need them (MySQL root password, Mongo users, Redis password, JWT settings, service `.env` keys). Committed YAML may reference `secretKeyRef` **names** but must not contain password values. Document the exact create commands. <br><br>**Priority:** Must &nbsp; **Risk:** Medium <br><br>- Task: List required Secret keys per workload (from current `env.example` / Compose `env_file`) — **0.5 h** <br>- Task: Create Secrets on the cluster; point Deployments at them; confirm pods no longer miss env — **0.5 h** <br>**Estimate:** 1.0 h |
| CR-06 | Health probes and CPU requests (HPA prerequisite) | User Service must have HTTP liveness and readiness probes on `GET /health` (already implemented in ASP.NET) and a **CPU request** (use `100m`) plus a CPU limit (`500m`). Without a CPU request, HPA cannot work. Nginx must have an HTTP probe on `GET /health` (already returns `ok` in `nginx.conf`). Other workloads should get a simple `httpGet /health` or exec probe **if time remains inside this 1.5 h**; it is acceptable that databases use a long `initialDelaySeconds` rather than a perfect exec probe. <br><br>**Priority:** Must &nbsp; **Risk:** Medium <br><br>- Task: Add probes + resources to User Service and Nginx — **1.0 h** <br>- Task: Confirm `kubectl get pods` shows Ready for userservice and nginx — **0.5 h** <br>**Estimate:** 1.5 h |
| CR-07 | User Service failover with two replicas | With two Ready `userservice` pods, deleting **one** of them must not take player API traffic down for more than a short blip. Nginx continues to proxy `/user/` to the Service, which still has the surviving pod. Kubernetes creates a replacement pod. Demo uses `kubectl delete pod <name> -n betrix` and `curl` to `http://localhost:80/user/health` (while Nginx is port-forwarded). JWT/session behavior is unchanged (tokens are not stored in the pod). <br><br>**Priority:** Must &nbsp; **Risk:** Medium <br><br>- Task: Set `replicas: 2` on User Service; confirm both Ready and both listed in the Service endpoints — **0.5 h** <br>- Task: Run and write down the delete-pod demo (commands + HTTP result) — **1.5 h** <br>**Estimate:** 2.0 h |
| CR-08 | HPA for User Service only | One HorizontalPodAutoscaler targets the User Service Deployment. Metric: CPU utilization **70%** of the request from CR-06. **minReplicas: 2**, **maxReplicas: 4**. Install metrics-server with the flags kind needs (documented in learning notes / ops doc; kind often needs `--kubelet-insecure-tls`). Provide a small load command using `hey`, `ab`, or a documented `kubectl run` busybox loop against `/user/health` through the port-forward. Success: `kubectl get hpa -n betrix` shows current replicas **greater than 2** after sustained load, or (if the API is too cheap to burn CPU) the demo uses a temporarily **lower CPU request** (for example `50m`) so the same load crosses 70%, then the ops notes explain that trick. Scale-down back toward 2 is observed after load stops (wait up to 5 minutes; do not fail the sprint if scale-down is slow, but scale-**up** must be shown). No HPA objects for other workloads. <br><br>**Priority:** Must &nbsp; **Risk:** High (metrics-server on kind is the usual time sink) <br><br>- Task: Install metrics-server; `kubectl top pods -n betrix` returns numbers — **1.0 h** <br>- Task: Write `k8s/hpa-userservice.yaml` and apply it — **0.5 h** <br>- Task: Load-generate and capture HPA scale-up evidence — **1.5 h** <br>**Estimate:** 3.0 h |
| CR-09 | Demo checklist and short operator notes | `Documents/Kubernetes-Operations.md` plus a README “Kubernetes” paragraph tell a future Operator: install Docker/kind/kubectl, create cluster, load images, create Secrets, `kubectl apply -f k8s/`, port-forward commands, failover demo, HPA demo, what is **not** scaled, and that database data may not survive pod restart. Include a copy-paste **demo checklist** the developer will execute at sprint review. Learning notes from CR-01 stay separate. <br><br>**Priority:** Should &nbsp; **Risk:** Low <br><br>- Task: Operations doc with exact commands — **1.5 h** <br>- Task: README pointer + sprint-review checklist filled with expected vs actual — **1.0 h** <br>**Estimate:** 2.5 h |

**Core effort total: 24.0 hours.**

### Stretch Requirements

Do **not** start these until CR-07 and CR-08 have been demonstrated. **Total if all done: 8.0 hours.** Unique IDs.

| ID | User Story / Requirement | Description, tasks, estimates, priority, risk |
| --- | --- | --- |
| SR-01 | Makefile shortcuts | `make k8s-cluster`, `k8s-apply`, `k8s-status`, `k8s-down` wrapping the documented commands. <br><br>**Priority:** Could &nbsp; **Risk:** Low <br><br>- Task: Add targets without breaking existing Compose targets — **1.0 h** <br>**Estimate:** 1.0 h |
| SR-02 | HPA for Admin Service | Same CPU HPA pattern, min 1 max 3, only if Admin Service also has a CPU request and `/health` probe. <br><br>**Priority:** Could &nbsp; **Risk:** Medium <br><br>- Task: Probe + request + HPA + short load on `/admin/health` — **1.5 h** <br>**Estimate:** 1.5 h |
| SR-03 | MySQL PersistentVolumeClaim | MySQL Deployment (or StatefulSet) keeps `/var/lib/mysql` on a 1Gi PVC so `kubectl delete pod` on MySQL does not wipe users. <br><br>**Priority:** Could &nbsp; **Risk:** Medium <br><br>- Task: PVC + volume mount + retest login after pod delete — **1.5 h** <br>**Estimate:** 1.5 h |
| SR-04 | Registry register upsert | Registry `POST /register` updates an existing `serviceName` instead of HTTP 409; Placement Game does not `Environment.Exit(1)` on duplicate. Enables a Registry pod-delete demo. <br><br>**Priority:** Could &nbsp; **Risk:** Medium <br><br>- Task: Small code change + demo — **1.5 h** <br>**Estimate:** 1.5 h |
| SR-05 | Ingress instead of port-forward | NGINX Ingress Controller on kind extraPortMappings, host `localhost`, paths matching current Nginx. <br><br>**Priority:** Could &nbsp; **Risk:** High <br><br>- Task: Controller + Ingress object + verify sign-in without port-forward — **2.5 h** <br>**Estimate:** 2.5 h |

---

## Scope Exclusions

A reasonable person might assume these are part of “Kubernetes failover and HPA.” They are **out of scope** so the 24-hour budget survives. IDs do not overlap core or stretch.

| ID | Assumed requirement | Why it is excluded |
| --- | --- | --- |
| EX-01 | Application code changes for configurable hosts | Service names will match Compose DNS. A host-env refactor is a 6+ hour project of its own. |
| EX-02 | Kubernetes Ingress (core) | Port-forward of existing Nginx is enough for a lab demo. Ingress is SR-05 only. |
| EX-03 | Multi-node kind cluster and `kubectl drain` | Node failover is a different lesson; core is **pod** failover. |
| EX-04 | EKS, GKE, AKS, or any paid cloud cluster | No cloud account in this sprint. |
| EX-05 | Helm, Kustomize overlays, Argo CD, Flux | Extra tools to learn; flat YAML is the teaching surface. |
| EX-06 | HPA on front ends, Registry, Payout, Placement Game, or databases | Front ends are not the API bottleneck for this demo. The others are unsafe or stateful at 1 replica. |
| EX-07 | Cluster Autoscaler (adding machines) | HPA adds **pods**, not kind nodes. |
| EX-08 | MySQL/Mongo/Redis replication or automatic leader election | Database HA is larger than this entire sprint. |
| EX-09 | Guaranteed database durability on pod restart (core) | PVCs are stretch SR-03 only. Core discloses possible data loss. |
| EX-10 | ZeroMQ reconnect in Admin Service | Payout stays one replica; Admin reconnect is a code project. Killing Payout is not a core demo. |
| EX-11 | Replacing ZeroMQ with Kafka/RabbitMQ | Unrelated rewrite. |
| EX-12 | Automated `verify.sh` / CI pipeline | Proof is the CR-09 checklist executed live or with pasted output. |
| EX-13 | PodDisruptionBudgets, NetworkPolicies, service mesh, TLS | Extra Kubernetes topics beyond beginner budget. |
| EX-14 | Prometheus/Grafana dashboards | `kubectl get hpa` and `kubectl top` are the metrics UI for core. |
| EX-15 | Removing Docker Compose | Compose stays for daily development. |
| EX-16 | New games, UI redesign, real-money payments | Product features unchanged. Betrix remains virtual-only. |
| EX-17 | Learning “all of Kubernetes” (Operators, CRDs, RBAC deep dive, etcd, CRI) | Only CR-01 materials are in budget. |
| EX-18 | Windows nodes, ARM production images, multi-architecture builds | Use the existing Linux Dockerfiles. |
| EX-19 | Migrating live Compose volumes into kind | First Kubernetes deploy is a fresh database. |
| EX-20 | Scaling Registry or Placement Game | In-memory map + unique name + 409/exit would crash-loop. |

---

## User Stories

User-facing requirements are those a Player, Admin, or Operator can see or do. Learning (CR-01) is captured as Operator stories that produce notes.

### CR-01 — Learning

#### US-CR01-01 Developer completes the assigned Kubernetes Basics modules

**Pre-Condition:** The developer has a browser and ~2.5 hours blocked on the calendar. No cluster is required yet.

**Steps:**

1. The developer opens Kubernetes Basics modules 1–4.
2. The developer writes, in `Documents/Kubernetes-Learning-Notes.md`, one paragraph each for Pod, Deployment, and Service, in their own words.
3. The developer lists two commands they will use later (`kubectl apply`, `kubectl get pods`).

**Expected result:** The notes file exists and does not paste the tutorial verbatim. The developer can answer “what restarts a dead container?” (kubelet / restart policy / Deployment replica) without looking it up.

#### US-CR01-02 Developer creates a throwaway kind cluster during learning

**Pre-Condition:** Docker is installed.

**Steps:**

1. The developer follows the kind quick start to create a cluster **not** necessarily named `betrix` (a name like `learn` is fine).
2. The developer runs `kubectl get nodes` and `kubectl run` a public `nginx` image.
3. The developer deletes that learn cluster.

**Expected result:** Notes include the exact commands that worked. The developer has seen `ContainerCreating` become `Running` once before Betrix YAML exists.

#### US-CR01-03 Developer skips out-of-scope topics on purpose

**Pre-Condition:** A tutorial sidebar links to Helm, Istio, or Operators.

**Steps:**

1. The developer sees those links while studying.

**Expected result:** Those topics are **not** in the learning notes as “to do this sprint.” Time stays on Pod/Deployment/Service/HPA.

#### US-CR01-04 Developer practices probe and HPA docs before implementing them

**Pre-Condition:** Week 2/3 learning slots from the schedule.

**Steps:**

1. The developer reads the probe task page and writes the difference between liveness and readiness in the notes.
2. In Week 3, the developer reads the HPA walkthrough and writes what `targetCPUUtilizationPercentage` means.

**Expected result:** CR-06 and CR-08 implementations match those definitions (readiness removes endpoints; HPA uses CPU vs request).

### CR-02 — Cluster

#### US-CR02-01 Operator creates the Betrix cluster

**Pre-Condition:** Docker, kind, and kubectl are installed. No cluster named `betrix` exists.

**Steps:**

1. The Operator runs the documented `kind create cluster` command with `k8s/kind/cluster.yaml`.
2. The Operator runs `kubectl get nodes`.

**Expected result:** One node is `Ready`. `kubectl` context points at the kind cluster.

#### US-CR02-02 Operator deletes the Betrix cluster

**Pre-Condition:** Cluster `betrix` exists.

**Steps:**

1. The Operator runs the documented delete command.

**Expected result:** `kind get clusters` no longer lists `betrix`. This is explicit; it is not required after every work session.

#### US-CR02-03 Operator does not need a second worker node

**Pre-Condition:** `k8s/kind/cluster.yaml` is written.

**Steps:**

1. The Operator inspects the file.

**Expected result:** Only a control-plane role is defined. No worker node blocks. No Ingress port maps are required in core.

### CR-03 / CR-04 / CR-05 — Deploy and use Betrix

#### US-CR04-01 Operator applies manifests into namespace `betrix`

**Pre-Condition:** Cluster exists. Images have been loaded (or this story is run after the load step in the ops doc).

**Steps:**

1. The Operator creates Secrets (CR-05).
2. The Operator runs `kubectl apply -f k8s/`.
3. The Operator runs `kubectl get pods -n betrix`.

**Expected result:** Pods exist for mysql, mongodb, redis, registryservice, payoutservice, placementgameservice, userservice (2), adminservice, userfrontend, adminfrontend, nginx. None stay `ImagePullBackOff` after `kind load`.

#### US-CR04-02 Operator loads local images into kind

**Pre-Condition:** Docker can build `Services/UserService/Dockerfile`.

**Steps:**

1. The Operator builds `betrix/user-service:latest` (and the other `betrix/*` images used).
2. The Operator runs `kind load docker-image` for each, `--name betrix`.

**Expected result:** User Service pods use the loaded image. `kubectl describe pod` does not show pull from a public registry for `betrix/*`.

#### US-CR04-03 Player opens the User Front End via port-forward

**Pre-Condition:** `userfrontend` pod is Running. Operator has run the documented port-forward to `localhost:8080`.

**Steps:**

1. The Player browses to `http://localhost:8080`.

**Expected result:** The existing Welcome to Betrix page loads (My Events / Open Events). No new UI.

#### US-CR04-04 Player API still uses localhost port 80

**Pre-Condition:** Nginx is port-forwarded to `localhost:80`. Front end env still has `NEXT_PUBLIC_BACKEND_URL=http://localhost:80/user`.

**Steps:**

1. The Player opens Sign in and submits a valid account (or registers first).

**Expected result:** Browser calls `http://localhost:80/user/...` and receives the same success/failure behavior as Compose. The Player does not type a pod IP.

#### US-CR04-05 Player is rejected on bad password

**Pre-Condition:** User Front End and User Service are reachable.

**Steps:**

1. The Player submits a wrong password.

**Expected result:** Login fails in the UI as today. Nginx and User Service pods do not restart.

#### US-CR04-06 Admin opens Admin Front End via port-forward

**Pre-Condition:** Admin Front End forwarded to `localhost:8081`; Nginx on port 80.

**Steps:**

1. The Admin browses to `http://localhost:8081` and signs in with an admin account.

**Expected result:** Admin pages load and call `http://localhost:80/admin/...`.

#### US-CR04-07 Admin is denied with a player account

**Pre-Condition:** A non-admin user exists.

**Steps:**

1. The Admin UI sign-in is used with player credentials.

**Expected result:** Access denied as today. Kubernetes is not an auth bypass.

#### US-CR04-08 Operator can reach User Service health through Nginx

**Pre-Condition:** Nginx port-forward to 80 is active. At least one userservice pod is Ready.

**Steps:**

1. The Operator runs `curl -sS -D- http://localhost:80/user/health`.

**Expected result:** HTTP 200. This is the URL used in failover and HPA demos.

#### US-CR04-09 Player sees a clear failure if port-forward is down

**Pre-Condition:** Manifests are applied but the Operator has not started port-forward.

**Steps:**

1. The Player opens `http://localhost:80/user/health` or the front end.

**Expected result:** Connection refused or browser error. The ops doc tells the Operator to start the three port-forwards. Kubernetes itself may still be healthy (`kubectl get pods`).

#### US-CR05-01 Operator creates Secrets without committing them

**Pre-Condition:** `.env` files exist locally as for Compose.

**Steps:**

1. The Operator runs the documented `kubectl create secret` commands.
2. The Operator runs `git status`.

**Expected result:** Secrets exist in namespace `betrix`. Git does not show a new file containing `JWT_KEY` or database passwords.

#### US-CR05-02 Operator with missing `.env` is blocked before a silent misconfigure

**Pre-Condition:** A required `.env` is missing.

**Steps:**

1. The Operator follows the ops doc create-secret step.

**Expected result:** The command fails with a missing-file error from kubectl or the shell. The ops doc says not to apply app Deployments until Secrets exist.

### CR-07 — Failover (Player / Operator)

#### US-CR07-01 Player API survives deletion of one User Service pod

**Pre-Condition:** Two userservice pods are Ready. Nginx is port-forwarded. `curl http://localhost:80/user/health` returns 200.

**Steps:**

1. The Operator lists pods and deletes **one** userservice pod by name.
2. The Operator immediately curls `http://localhost:80/user/health` again (retry up to 10 seconds).

**Expected result:** Health becomes 200 on the surviving pod. A new pod appears and becomes Ready. The Player is not asked to “restart Docker Compose.”

#### US-CR07-02 Signed-in Player does not lose the JWT because a pod died

**Pre-Condition:** Player is signed in. Two userservice replicas.

**Steps:**

1. The Operator deletes one userservice pod.
2. The Player refreshes Open Events.

**Expected result:** The Player stays signed in (JWT in the browser). They are not another user’s session.

#### US-CR07-03 Operator sees only one pod during a double-delete (degraded)

**Pre-Condition:** Two userservice pods.

**Steps:**

1. The Operator deletes **both** userservice pods at once.
2. The Operator curls health every 2 seconds for up to 60 seconds.

**Expected result:** There may be an outage. Deployment recreates pods. Health 200 returns before 60 seconds if images are already on the node. This story proves restart, not zero downtime.

#### US-CR07-04 Killing Nginx briefly drops the edge, then it returns

**Pre-Condition:** Nginx replica is 1.

**Steps:**

1. The Operator deletes the nginx pod.
2. The Operator waits for a new nginx pod Ready and restarts port-forward if the forwarding process died.
3. The Operator curls `/user/health`.

**Expected result:** After Nginx is back, health works. Core does **not** claim zero-downtime Nginx (only one replica).

#### US-CR07-05 Player does not expect Registry/Payout failover to be seamless

**Pre-Condition:** Ops doc is written.

**Steps:**

1. The Operator reads the “what we do not fail over” section.

**Expected result:** The doc states Registry, Payout, Placement Game, and databases are single-replica; deleting them may drop game registration or payouts until restart, and databases may lose data.

### CR-08 — HPA (Operator / Player)

#### US-CR08-01 Operator watches User Service add a pod under load

**Pre-Condition:** HPA exists. metrics-server works. `kubectl top pods` shows CPU. min replicas = 2.

**Steps:**

1. The Operator records `kubectl get hpa -n betrix` (replicas = 2).
2. The Operator starts the documented load command for at least 3 minutes.
3. The Operator runs `kubectl get hpa -n betrix` and `kubectl get pods -l app=userservice -n betrix`.

**Expected result:** Desired or current replicas is **3 or 4**. The new pod becomes Ready. `curl` health still works during the test.

#### US-CR08-02 Player can still open the site during scale-up

**Pre-Condition:** Load test is running.

**Steps:**

1. The Player reloads the home page and retries sign-in or health a few times.

**Expected result:** The UI or health mostly succeeds. A single 502 is allowed; a sustained outage is a defect.

#### US-CR08-03 Operator sees no HPA on mysql

**Pre-Condition:** Full apply is done.

**Steps:**

1. The Operator runs `kubectl get hpa -n betrix`.

**Expected result:** Only `userservice` (exact name as in YAML) appears. mysql, redis, registry, payout are absent.

#### US-CR08-04 Operator understands a failed scale-up caused by missing metrics

**Pre-Condition:** HPA object exists but metrics-server is not installed.

**Steps:**

1. The Operator runs `kubectl describe hpa -n betrix`.

**Expected result:** Message indicates metrics are unavailable. The ops doc’s troubleshooting section says to install metrics-server before blaming the load tool. Sprint proof requires this to be **fixed**, not left in `<unknown>`.

#### US-CR08-05 Operator stops load and does not panic if scale-down is slow

**Pre-Condition:** Replicas rose above 2.

**Steps:**

1. The Operator stops the load generator.
2. The Operator waits up to 5 minutes and rechecks HPA.

**Expected result:** Replicas stay at most 4. They should trend toward 2. Sprint pass does not require hitting 2 again if the HPA stabilization window is longer; notes record the window.

### CR-09 — Operator documentation

#### US-CR09-01 New Operator follows the operations doc

**Pre-Condition:** Docker, kind, kubectl, filled `.env` files.

**Steps:**

1. Someone other than the author (or the author on a cold start) follows `Documents/Kubernetes-Operations.md` from the top.

**Expected result:** They reach a running User Service health curl and know how to run the failover and HPA demos. Missing steps are defects in CR-09.

#### US-CR09-02 Sprint review uses the checklist

**Pre-Condition:** Core is implemented.

**Steps:**

1. The Operator prints or opens the demo checklist in the ops doc.
2. The Operator executes each box: cluster up, pods Ready, health curl, delete one userservice pod, load test HPA.

**Expected result:** Each box has a command and a place to paste output. All Must boxes are checked.

---

## Technical Stories

### TS-CR02-01 Node image is pinned

**Pre-Condition:** `k8s/kind/cluster.yaml` exists.

**Steps:**

1. Open the file and read `image:`.

**Expected result:** A specific `kindest/node:v1.x.y` digest or tag is set. Not `latest`.

### TS-CR03-01 `kubectl apply -f k8s/` ignores nothing important except secrets

**Pre-Condition:** YAML committed.

**Steps:**

1. Run `kubectl apply -f k8s/ --dry-run=client`.

**Expected result:** Client validation succeeds. Secret **values** are not in those files. A comment or ops doc states Secrets are created separately.

### TS-CR04-01 Service DNS matches compiled host names

**Pre-Condition:** Services are applied.

**Steps:**

1. `kubectl get svc -n betrix`.
2. Compare names to code: `redis:6379`, `mongodb`, `registryservice`, `payoutservice`, `userservice`.

**Expected result:** Those names exist. A debug `kubectl run` with `nslookup userservice.betrix.svc.cluster.local` (or short `userservice`) resolves.

### TS-CR04-02 Payout Service has two ports

**Pre-Condition:** `payoutservice` Service exists.

**Steps:**

1. Inspect the Service YAML.

**Expected result:** Port 5000 (HTTP health) and port 3000 (ZeroMQ) are both listed so Admin Service’s existing `tcp://payoutservice:3000` still works.

### TS-CR04-03 Nginx config is the repo file, not a rewrite

**Pre-Condition:** Nginx ConfigMap exists.

**Steps:**

1. Compare ConfigMap data to `Nginx/nginx.conf`.

**Expected result:** `/user/` and `/admin/` still `proxy_pass` to `userservice:8080` and `adminservice:8080`. No Ingress annotations in core.

### TS-CR04-04 User Service has two pods behind one Service

**Pre-Condition:** CR-07 replicas applied.

**Steps:**

1. `kubectl get endpoints userservice -n betrix`.

**Expected result:** Two pod IPs (until a delete). Nginx has a single upstream name `userservice`; Kubernetes load-balances.

### TS-CR05-01 Pod env comes from secretKeyRef

**Pre-Condition:** User Service Deployment applied.

**Steps:**

1. `kubectl describe deploy` for userservice (or the YAML).

**Expected result:** `JWT_KEY` and database password keys are `secretKeyRef`, not plaintext in git.

### TS-CR06-01 Readiness failure removes User Service from endpoints

**Pre-Condition:** Two replicas, probes configured.

**Steps:**

1. Identify probe path `/health`.
2. If a replica is not Ready, check Endpoints.

**Expected result:** Not-Ready pod IP is absent. Nginx/Service traffic goes to the Ready pod only.

### TS-CR06-02 HPA preconditions are present

**Pre-Condition:** CR-06 and CR-08 YAML exist.

**Steps:**

1. Inspect User Service `resources.requests.cpu`.
2. `kubectl describe hpa`.

**Expected result:** CPU request is set. HPA does not report “missing request for cpu.”

### TS-CR08-01 metrics-server works on kind

**Pre-Condition:** metrics-server installed per ops doc.

**Steps:**

1. Wait ~60 seconds.
2. `kubectl top pods -n betrix`.

**Expected result:** CPU/memory numbers. Not `Metrics API not available`.

### TS-CR08-02 HPA caps at four User Service pods

**Pre-Condition:** Heavy load for 10 minutes.

**Steps:**

1. Watch `kubectl get hpa -n betrix`.

**Expected result:** `replicas` never exceeds 4.

### TS-CR08-03 Other Deployments stay at replica 1 during the User Service load test

**Pre-Condition:** Load aimed at `/user/health`.

**Steps:**

1. Compare `kubectl get deploy -n betrix` before and during load.

**Expected result:** `adminservice`, `registryservice`, `mysql` replica counts unchanged.

### TS-CR01-01 Learning notes are part of the sprint deliverable

**Pre-Condition:** CR-01 time was used.

**Steps:**

1. Open `Documents/Kubernetes-Learning-Notes.md`.

**Expected result:** File exists with dated notes and commands. Empty file fails CR-01.

---

## Mock Ups

### M-01 Lab architecture (core)

```mermaid
flowchart TB
  subgraph host [Developer machine]
    B[Browser localhost:8080 / 8081]
    C[curl localhost:80]
    PF[kubectl port-forward]
  end

  subgraph kind [kind cluster betrix — 1 node]
    NG[nginx x1]
    US[userservice x2 + HPA]
    AS[adminservice x1]
    UF[userfrontend x1]
    AF[adminfrontend x1]
    PG[placementgameservice x1]
    PAY[payoutservice x1]
    REG[registryservice x1]
    SQL[mysql x1]
    MONGO[mongodb x1]
    REDIS[redis x1]
    MS[metrics-server]
  end

  B --> PF
  C --> PF
  PF --> UF
  PF --> AF
  PF --> NG
  NG --> US
  NG --> AS
  US --> SQL
  US --> MONGO
  US --> REDIS
  US --> REG
  AS --> PAY
  MS --> US
```

### M-02 What scales vs what does not

```text
HPA + failover demo
  userservice     min 2  max 4   CPU 70%     <— only core autoscaler

Restart only (1 replica, no HPA)
  nginx, adminservice, front ends, placement, payout, registry
  mysql, mongodb, redis   (data may reset on pod delete)
```

### M-03 Failover (User Service)

```mermaid
sequenceDiagram
  actor Player
  participant Nginx
  participant A as userservice-a
  participant B as userservice-b
  participant RS as ReplicaSet

  Player->>Nginx: GET /user/health
  Nginx->>A: proxy
  A-->>Player: 200
  Note over A: kubectl delete pod A
  Player->>Nginx: GET /user/health
  Nginx->>B: proxy
  B-->>Player: 200
  RS->>RS: create userservice-c
```

### M-04 HPA

```mermaid
sequenceDiagram
  participant Load as hey/ab against /user/health
  participant US as userservice pods
  participant MS as metrics-server
  participant HPA as HPA
  Load->>US: CPU above 70% of 100m
  HPA->>MS: average CPU
  HPA->>US: scale 2 → 3 or 4
  Load->>US: Service spreads requests
```

### M-05 Operator demo flow

```text
1. kind create cluster --name betrix --config k8s/kind/cluster.yaml
2. docker build + kind load docker-image (betrix/*)
3. kubectl create secret generic ... --from-env-file ...
4. kubectl apply -f k8s/
5. kubectl -n betrix port-forward svc/nginx 80:80
   kubectl -n betrix port-forward svc/userfrontend 8080:8080
   kubectl -n betrix port-forward svc/adminfrontend 8081:8080
6. curl http://localhost:80/user/health
7. kubectl delete pod <one-userservice> -n betrix
   curl again → 200
8. start load → kubectl get hpa -n betrix → replicas > 2
```

### M-06 Port-forward map (no Ingress)

```text
Host                     Cluster Service
localhost:80      →      nginx:80         → /user/ → userservice:8080
                                          → /admin/ → adminservice:8080
localhost:8080    →      userfrontend:8080
localhost:8081    →      adminfrontend:8080
```

---

## Special Terms / Definitions

| Term | Definition |
| --- | --- |
| Betrix | This repository’s virtual-only local-game betting system. No real money. |
| Player | User of the User Front End. |
| Admin | User of the Admin Front End. |
| Operator | Person who runs kind/kubectl and the sprint demo. |
| Compose | Current Docker Compose setup in `compose.yml`. |
| Kubernetes | Orchestrator that runs Pods, restarts them, and can change replica counts. |
| kind | Kubernetes-in-Docker; the only cluster type in core. |
| kubectl | Command-line tool to talk to the cluster. |
| Namespace `betrix` | Isolated name area for all lab objects. |
| Pod | One running copy of a container (plus probes) on the cluster. |
| Deployment | Object that keeps N copies of a Pod running. |
| Service | Stable DNS name inside the cluster (must match Compose host names here). |
| Replica | One Pod copy. “2 replicas” means two User Service Pods. |
| Failover (this sprint) | If one User Service Pod dies, traffic uses the other Pod and Kubernetes starts a replacement. |
| HPA | Horizontal Pod Autoscaler: adds/removes User Service Pods from CPU usage. |
| metrics-server | Add-on that reports Pod CPU/memory so HPA can work. |
| Probe | Periodic health check. Liveness restarts a container; readiness takes it out of the Service. |
| Secret | Password/JWT data in the cluster, created from `.env`, not committed. |
| ConfigMap | Non-secret files/settings (Nginx config, MySQL init SQL). |
| Port-forward | kubectl feature that publishes a Service on the Operator’s localhost. Replaces Ingress in core. |
| emptyDir | Disk that lives only as long as the Pod. Used for databases in core; data may vanish on restart. |
| Image load | `kind load docker-image` copies a local image into kind. |
| Registry | In-memory directory of game engines (Placement Game). Not scaled in core. |
| ZeroMQ | Socket used between Admin Service and Payout Service. Not reworked in core. |

---

## Risks and Mitigations

| Risk | Likelihood | Impact | Mitigation |
| --- | --- | --- | --- |
| Learning consumes Week 1 entirely | High | YAML starts late | CR-01 is capped at 6 h and a fixed reading list. No extra courses. |
| First Deployments spend all of Week 2 in CrashLoop | High | No time for HPA | Service names match Compose; no code changes. Copy env from Compose. |
| kind node too small for MySQL 6G | High | Pending pods | Hard memory caps in CR-04. |
| metrics-server TLS on kind | High | HPA stuck | 1 h budget + ops troubleshooting; kind-insecure-tls flags. |
| `/user/health` too cheap to raise CPU | Medium | Cannot show scale-up | Lower CPU request for the demo; document it. |
| Port-forward dies when Nginx pod is deleted | Medium | False demo failure | Checklist says restart port-forward; failover **story** is User Service, not Nginx. |
| Scope creep back to v1.0 (Ingress, PVCs, four HPAs) | High | Miss 24 h | Exclusions EX-01–EX-20; stretch locked until demo works. |

---

## Priority and week plan

| Priority | Meaning |
| --- | --- |
| Must | Demo fails without it. |
| Should | CR-09 write-up; still required for a professional handoff. |
| Could | Stretch only. |

| Week | Hours | IDs |
| --- | --- | --- |
| 1 | 8 | CR-01 (4 h) + CR-02 + CR-03 + start CR-04 |
| 2 | 8 | CR-01 probe reading (0.5 h) + finish CR-04 + CR-05 + CR-06 |
| 3 | 8 | CR-01 HPA reading (1.5 h) + CR-07 + CR-08 + CR-09 |

If behind at the start of Week 3: keep CR-01 HPA reading, CR-07, CR-08. Shorten CR-09 to a one-page checklist. Drop Admin Front End from the apply set only if pods will not schedule; keep Nginx + User Service + MySQL.

---

## Sprint Proof / Definition of Done

The sprint is complete when **all** of the following are true.

1. `Documents/Kubernetes-Learning-Notes.md` exists and shows the assigned topics were actually studied (CR-01).
2. `k8s/` contains the kind config and Deployments/Services described in CR-02–CR-08.
3. `Documents/Kubernetes-Operations.md` plus a README Kubernetes pointer exist (CR-09).
4. Live or pasted evidence:
   - `kubectl get nodes` (1 Ready node)
   - `kubectl get pods,svc,hpa -n betrix`
   - `curl` HTTP 200 for `http://localhost:80/user/health` through port-forward
   - delete **one** userservice pod; curl 200 still succeeds
   - `kubectl get hpa` showing replicas **> 2** under load (or documented CPU-request trick that still shows scale-up)
5. No Secret values in git.
6. Compose still starts for ordinary development (`make up` / existing flow). Kubernetes YAML does not replace Compose.
7. Stretch SR-01–SR-05 may be undone or incomplete without failing the sprint.

### Traceability

| ID | Primary proof |
| --- | --- |
| CR-01 | Learning notes file with Pod/Deployment/Service/HPA definitions and commands |
| CR-02 | kind cluster `betrix`, one Ready node, pinned node image |
| CR-03 | `k8s/` folder applyable with `-f` |
| CR-04 | Pods for the Compose workloads; Service names match Compose DNS; images loaded |
| CR-05 | Secrets in cluster; not in git |
| CR-06 | User Service `/health` probes + `requests.cpu` |
| CR-07 | Two userservice pods; delete one; health still 200 |
| CR-08 | One HPA; metrics-server; replica count increases |
| CR-09 | Ops doc + demo checklist |

---

## Document history

| Version | Date | Notes |
| --- | --- | --- |
| 1.0 | 2026-08-17 | 54-hour draft; too large for available time |
| 2.0 | 2026-08-17 | Resized to **24 hours** including **6 hours Kubernetes learning**; dropped Ingress, code refactors, PVCs, multi-HPA, and automated verify from core |
