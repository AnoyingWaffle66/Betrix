FROM node:20-alpine

WORKDIR /src/app

COPY package*.json ./

RUN npm install
RUN apk add curl

COPY . .

RUN npm run build

EXPOSE 8080

CMD ["npm", "run", "start", "--", "-p", "8080"]
