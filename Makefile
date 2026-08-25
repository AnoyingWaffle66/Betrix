SHELL := /bin/bash
KUBE_COMPOSE_SERVICES := user-service admin-service user-front-end admin-front-end placement-game-service payout-service registry-service
KIND_CLUSTER_CONFIG := k8s/kind/kind-cluster.yaml

ifneq (,$(wildcard .env))
include .env
endif

.PHONY: up down logs rebuild status check-env help up-kube down-kube restart-kube

build: check-env
	@echo "Building docker containers"
	docker compose up --build -d

up: check-env
	@echo "Starting docker containers..."
	docker compose up -d

stop:
	@echo "Stoping docker containers..."
	docker compose stop

down:
	@echo "Destroying docker containers..."
	docker compose down

logs:
	@echo "Tailing docker logs..."
	docker compose logs -f

rebuild: down
	@echo "Rebuilding docker containers..."
	docker compose build --no-cache
	$(MAKE) up

status:
	@docker compose ps

check-env:
	@python3 ./BuildScripts/check_env.py
	@echo -e "\033[92mEnvironment Check passed, proceeding to target... \033[0m\n"

up-kube: check-env
	@missing=(); \
	for svc in $(KUBE_COMPOSE_SERVICES); do \
		img="betrix/$${svc}:latest"; \
		if docker image inspect "$$img" >/dev/null 2>&1; then \
			echo "$$img found locally."; \
		else \
			echo "$$img not found locally."; \
			missing+=("$$svc"); \
		fi; \
	done; \
	if (( $${#missing[@]} )); then \
		printf "Build missing images with docker compose? [y/N] "; \
		read -r ans </dev/tty; \
		if [[ "$$ans" =~ ^[Yy] ]]; then \
			docker compose build "$${missing[@]}"; \
		else \
			echo "Skipping image build."; \
		fi; \
	fi
	@test -n "$(NGINX_PORT)" || { echo "NGINX_PORT is missing from .env"; exit 1; }
	NGINX_PORT=$(NGINX_PORT) envsubst '$${NGINX_PORT}' < $(KIND_CLUSTER_CONFIG) | kind create cluster --config=-
	docker update --cpus=6 --memory=8g --memory-swap=8g betrix-control-plane
	@for svc in $(KUBE_COMPOSE_SERVICES); do \
		img="betrix/$${svc}:latest"; \
		if docker image inspect "$$img" >/dev/null 2>&1; then \
			kind load docker-image "$$img" --name betrix; \
		else \
			echo "Skipping kind load; $$img is not present."; \
		fi; \
	done
	kubectl create secret generic userservice-secrets \
		--from-env-file=.env \
		--from-env-file=Services/UserService/.env \
		--dry-run=client -o yaml | kubectl apply -f -
	kubectl create secret generic adminservice-secrets \
		--from-env-file=.env \
		--from-env-file=Services/AdminService/.env \
		--dry-run=client -o yaml | kubectl apply -f -
	kubectl create secret generic payoutservice-secrets \
		--from-env-file=Services/PayoutService/.env \
		--dry-run=client -o yaml | kubectl apply -f -
	kubectl create secret generic registryservice-secrets \
		--from-env-file=Services/RegistryService/.env \
		--dry-run=client -o yaml | kubectl apply -f -
	kubectl create configmap nginx --from-file=nginx.conf=Nginx/nginx.conf \
		--dry-run=client -o yaml | kubectl apply -f -
	kubectl create configmap mysql-init --from-file=MysqlInit.sql=Databases/MySQL/MysqlInit.sql \
		--dry-run=client -o yaml | kubectl apply -f -
	kubectl apply -f k8s/
	kubectl wait --for=condition=available --timeout=120s deployment/nginx
	@echo "Nginx is on http://127.0.0.1:$(NGINX_PORT)/"

down-kube:
	kind delete cluster --name betrix

restart-kube: down-kube up-kube

watch-pods:
	watch "kubectl get pods"

help:
	@echo "Available targets:"
	@echo "  up        - Start docker containers"
	@echo "  down      - Destroy docker containers"
	@echo "  stop      - Stop docker containers"
	@echo "  logs      - Tail docker logs"
	@echo "  rebuild   - Rebuild docker containers"
	@echo "  status    - Show docker container status"
	@echo "  check-env - Ensure all .env files are valid and filled in"

