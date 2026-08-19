SHELL := /bin/bash
LOAD_IMAGES ?= false

.PHONY: up down logs rebuild status check-env help up-kube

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

up-kube:
	kind create cluster --config k8s/kind/kind-cluster.yaml
	docker update --cpus=6 --memory=8g --memory-swap=8g betrix-control-plane
ifeq ($(LOAD_IMAGES),true)
	@echo "load image can fail if betrix/user-service:latest isn't on local machine"
	@echo "build image first then run 'make up-kube' again"
	kind load docker-image betrix/user-service:latest --name betrix
endif
	kubectl create secret generic userservice-secrets \
		--from-env-file=.env \
		--from-env-file=Services/UserService/.env
	kubectl apply -f k8s/

help:
	@echo "Available targets:"
	@echo "  up        - Start docker containers"
	@echo "  down      - Destroy docker containers"
	@echo "  stop      - Stop docker containers"
	@echo "  logs      - Tail docker logs"
	@echo "  rebuild   - Rebuild docker containers"
	@echo "  status    - Show docker container status"
	@echo "  check-env - Ensure all .env files are valid and filled in"

