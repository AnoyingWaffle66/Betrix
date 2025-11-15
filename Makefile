SHELL := /bin/bash

.PHONY: up down logs rebuild status check-env help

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

help:
	@echo "Available targets:"
	@echo "  up        - Start docker containers"
	@echo "  down      - Destroy docker containers"
	@echo "  stop      - Stop docker containers"
	@echo "  logs      - Tail docker logs"
	@echo "  rebuild   - Rebuild docker containers"
	@echo "  status    - Show docker container status"
	@echo "  check-env - Ensure all .env files are valid and filled in"

