const env = process.env;

const express = require('express')
const app = express()
app.get("/health", (req, res) => {
    res.status(200).send("healthy");
})

app.listen(5000, function (err){
    if (err) console.log(err);
    console.log(`Heath check on port 5000`);
})

const zmq = require("zeromq");
const PORT = process.env.PORT || 3000

const redis = require('redis');

const client = redis.createClient({
    password: env.REDIS_PASSWORD,
    socket: {
        host: "redis",
        port: env.REDIS_PORT
    }
});

client.on('error', err => console.log("Redis Error", err));



async function run() {
    const sock = new zmq.Pull();

    await sock.bind(`tcp://*:${PORT}`);
    console.log(`Listener on port ${PORT}`);

    for await (const [msg] of sock) {
        console.log(JSON.parse(msg.toString()))
        payout(JSON.parse(msg.toString()));
    }
}

async function payout(msg) {
    var baseUrl = await getPayoutUrl(msg.gameType);
    var body = {
        "gameData": msg.gameData,
        "gameResults": msg.gameResults,
        "bets": msg.bets
    }
    
    console.log(body);

    const url = new URL("/payout", baseUrl).toString();
    console.log(url);
    var response = await fetch(url, {
        "method": "POST",
        headers: {
            "Content-Type": "application/json"
        },
        "body": JSON.stringify(body)
    })
    
    if (response.Ok){
        console.log(await response.json())
    } else {
        console.log(response.status + "\n" + JSON.stringify(await response.text()))
    }
}

async function clearRedis(){
    
}

async function getPayoutUrl(gameType) {
    var payoutUrl;
    await fetch(`http://registryservice:5000/registered/${gameType}/url`)
        .then(response => response.text())
        .then(data => {
            payoutUrl = data;
        });
    return payoutUrl;
}

run().catch(err => console.log(err));

