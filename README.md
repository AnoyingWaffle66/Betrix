# NeuBet

NeuBet is a system designed to assist the Neumont Casino Club in running events and automating the handling of "money".  
It manages games, user logins, and related services, all containerized via Docker.

## Features
- MongoDB, MySQL, Redis database containers for data persistence.
- Nginx reverse proxy to route requests between services.
- Modular design for adding new services easily.
- Environment variables externalized for secure configuration.
- Initial OpenAPI documentation included.

## Getting Started

### Prerequisites

- Docker and Docker Compose installed.
- `make` installed for convenience commands.

### Setup

1. Copy `.env.example` to `.env` and fill in all required environment variables.
2. Run `make up` to start all containers.
3. Access the system through the configured Nginx port.

### Adding New Services

- Add new services to `docker-compose.yml`.
- Provide service-specific `.env` files.
- Configure Nginx routing accordingly.
- Add tests to the `tests/` folder as the project grows.

## Environment Variables

All environment variables are managed through `.env` files, not tracked by git for security. See `.env.example` for required keys.

## Testing

Basic test scaffolding is set up using [your testing framework here]. Add tests inside the `tests/` folder.

## License

[Choose a license, see below.]

## Contributing

Feel free to fork and submit pull requests, or update for future club presidents!

## Contact

For questions or help, contact [Your Name] or the Neumont Casino Club team.

