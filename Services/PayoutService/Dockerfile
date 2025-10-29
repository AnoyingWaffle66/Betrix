FROM node:18-alpine

WORKDIR /usr/src/app

COPY package*.json ./

RUN npm install
RUN apk add curl

COPY . .

EXPOSE 3000

# Define the command to run your application
CMD [ "node", "server.js" ]
