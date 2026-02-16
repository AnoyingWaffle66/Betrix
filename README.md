# Betrix

Betrix is an automated system for handling the virtual betting of local games. Betrix never handles any real money or items of value. Betrix should never be used to facilitate actual gambling beyond friendly competition.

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
2. Run `make up` to start all containers or run `make` to build the system.
3. Access the system through the configured Nginx port.

### Adding New Services

- Add new services to `docker-compose.yml`.
- Provide service-specific `.env` files.
- Configure Nginx routing accordingly.

## Environment Variables

All environment variables are managed through `.env` files, not tracked by git for security. See `.env.example` for required keys.



## License

MIT License

## Contact

For questions or help, contact Matthew Stratton

