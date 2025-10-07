#!/usr/bin/env python3
import sys
from pathlib import Path

def parse_env_file(filepath):
    """Parse an env file into a dict of key-value pairs, ignoring comments and empty lines."""
    env_vars = {}
    with open(filepath, 'r', encoding='utf-8') as f:
        for line in f:
            line = line.strip()
            if not line or line.startswith('#'):
                continue
            if '=' not in line:
                print(f"ERROR: Invalid line (no '=') in {filepath}: {line}")
                sys.exit(1)
            key, value = line.split('=', 1)
            key = key.strip()
            value = value.strip()
            if not key:
                print(f"ERROR: Empty key in {filepath}")
                sys.exit(1)
            if key in env_vars:
                print(f"ERROR: Duplicate key '{key}' in {filepath}")
                sys.exit(1)
            env_vars[key] = value
    return env_vars

def check_env(service_name, env_example_path, env_path):
    print(f"Checking {service_name} .env file...")
    if not env_path.exists():
        print(f"ERROR in {service_name}: Missing .env file at {env_path}. Copy env.example and fill in variables.")
        sys.exit(1)

    env_example_vars = parse_env_file(env_example_path)
    env_vars = parse_env_file(env_path)

    for key in env_example_vars:
        if key not in env_vars:
            print(f"ERROR in {service_name}: Missing key '{key}' in {env_path}")
            sys.exit(1)
        if env_vars[key].strip() == '':
            print(f"ERROR in {service_name}: Key '{key}' in {env_path} is empty or whitespace")
            sys.exit(1)

    print(f"Done checking {service_name} .env")

def main():
    root = Path(__file__).resolve().parent.parent
    print(f"Using project root: {root}")

    root_env_example = root / 'env.example'
    root_env = root / '.env'

    if root_env_example.exists():
        check_env("Project Root", root_env_example, root_env)

    services_dir = root / 'Services'
    if services_dir.exists():
        for service_dir in services_dir.iterdir():
            if service_dir.is_dir():
                env_example_path = service_dir / 'env.example'
                env_path = service_dir / '.env'
                if env_example_path.exists():
                    check_env(service_dir.name, env_example_path, env_path)

    print("All .env files are valid and properly filled.")

if __name__ == '__main__':
    main()
