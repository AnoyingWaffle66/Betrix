import os
import re

RED = '\033[91m'
GREEN = '\033[92m'
YELLOW = '\033[93m'
RESET = '\033[0m'

ROOT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))

def abort(message):
    print(F"{RED}ERROR OCCURED:\n\t{message}\n{RED}ABORTING{RESET}")
    exit(1)

def check_needs_quotes(key, value):
    print(key,value)
    if ((value.startswith('"') and value.endswith('"')) or (value.startswith("'") and value.endswith("'"))): return
    if bool(re.search(r'[ \t$#&!]', value)): print(f"{YELLOW}WARNING: Value for {key} contains a special character and should be quoted")

def check_env_and_example(directory_path):
    example_file_path = os.path.join(directory_path, "env.example")
    if not os.path.exists(example_file_path): return False

    env_file_path = os.path.join(directory_path, '.env')
    if not os.path.exists(env_file_path):
        print(f"{RED}Error: example.env file is present, but .env file not found\n\tABORTING BUILD{RESET}")
        exit(1)

    vars = []
    try:
        with open(example_file_path, 'r') as example_file:
            for line in example_file:
                if not line.strip() or line.startswith('#'): continue
                parts = line.split("=", 1)
                if len(parts) < 2: abort("One or more line is missing a key or value")
                parts[0] = parts[0].strip();
                parts[1] = parts[1].strip();
                vars.append(parts[0])

    except Exception as e:
        abort(f"{RED}UNEXPECTED ERROR: {RESET}{e}")
        
    try:
        with open(env_file_path, 'r') as env_file:
            for line in env_file:
                if not line.strip() or line.startswith('#'): continue
                parts = line.split("=", 1)
                if len(parts) < 2: abort("One or more line is missing a key or value")
                parts[0] = parts[0].strip();
                parts[1] = parts[1].strip();
                if parts[0] in vars: vars.remove(parts[0])

    except Exception as e:
        abort(f"{RED}UNEXPECTED ERROR: {RESET}{e}")
        
    if vars: abort(f"The following variables not present in .env file:\n\t\t{YELLOW}{' '.join(vars)}")
    return True



def main():
    print(f"{YELLOW}Checking for ENV in Project Root...{RESET}")
    if not check_env_and_example(ROOT_DIR):
        exit(1)
    print(f"{GREEN}Check Successful\n{RESET}")
    
    services_path = os.path.join(ROOT_DIR, "Services")
    
    for item in os.listdir(services_path):
        folder_path = os.path.join(services_path, item)
        if os.path.isdir(folder_path):
            print(f"{YELLOW}Checking {item} Directory...{RESET}")
            if check_env_and_example(folder_path):
                print(f"{GREEN}.env File verified{RESET}")
            else:
                print(f"{YELLOW}No env.example File Found{RESET}")

if __name__ == '__main__':
    main()
