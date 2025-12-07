FROM node:20-alpine

WORKDIR /src/app

COPY package*.json ./

RUN npm install
RUN apk add curl

COPY . .

RUN npm run build

EXPOSE 8080

RUN adduser -D appuser
USER appuser
CMD ["npm", "run", "start", "--", "-p", "8080"]
