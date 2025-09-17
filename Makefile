check-env:
	@if [ ! -f .env ]; then \
		echo "ERROR: .env file missing! Copy env.example to .env and fill in variables."; \
		exit 1; \
	fi

	@for dir in Services/*/ ; do \
		if [ ! -f "$${dir}.env" ]; then \
			echo "ERROR: Missing .env file in $$dir. Copy env.example to $$dir.env and fill in variables."; \
			exit 1; \
		fi \
	done

up: check-env
	docker-compose up -d

down:
	docker-compose down

logs:
	docker-compose logs -f
