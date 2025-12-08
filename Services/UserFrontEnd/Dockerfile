#FROM node:20-alpine
FROM node:20-slim

WORKDIR /src/app

COPY package*.json ./

RUN npm install
#RUN apk add curl
RUN apt-get update && \
    apt-get install -y --no-install-recommends curl && \
    rm -rf /var/lib/apt/lists/*

COPY . .

RUN npm run build

EXPOSE 8080

#RUN adduser -D appuser
RUN adduser --disabled-password --gecos "" appuser
USER appuser
CMD ["npm", "run", "start", "--", "-p", "8080"]
