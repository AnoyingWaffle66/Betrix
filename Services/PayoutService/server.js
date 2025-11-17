const env = process.env;

//Express
const express = require('express')
const app = express()
app.get("/health", (req, res) => {
    res.status(200).send("healthy");
})

app.listen(5000, function (err) {
    if (err) console.log(err);
    console.log(`Heath check on port 5000`);
})

//Redis
const redis = require('redis');

const redisClient = redis.createClient({
    password: env.REDIS_PASSWORD,
    socket: {
        host: "redis",
        port: env.REDIS_PORT
    }
});

redisClient.on('error', err => console.log("Redis Error", err));

//MongoDB
const { MongoClient, ServerApiVersion } = require('mongodb');
const user = encodeURIComponent(env.MONGODB_USER)
const password = encodeURIComponent(env.MONGODB_PASSWORD)
const uri = `mongodb://${user}:${password}@mongodb:27017/?authSource=admin`;
console.log(uri);
const mongoClient = new MongoClient(uri)


//Zero MQ
const zmq = require("zeromq");
const PORT = process.env.PORT || 3000

async function run() {
    const sock = new zmq.Pull();

    await sock.bind(`tcp://*:${PORT}`);
    console.log(`Listener on port ${PORT}`);

    for await (const [msg] of sock) {
        payout(JSON.parse(msg.toString()));
    }
}


async function payout(msg) {
    console.log(msg);
    var baseUrl = await getPayoutUrl(msg.gameType);
    if (msg.bets.length != 0) {
        var body = {
            "gameData": msg.gameData,
            "gameBetsData": msg.gameBetsData,
            "gameResults": msg.gameResults,
            "bets": msg.bets
        }
        console.log(body);

        const url = new URL("/payout", baseUrl).toString();
        var response = await fetch(url, {
            "method": "POST",
            headers: {
                "Content-Type": "application/json"
            },
            "body": JSON.stringify(body)
        })

        if (response.ok) {
            var bets = await response.json();
            if (await updateUsers(bets, msg.eventId)) {

                await closeBets(msg.eventId, msg.gameId);
                await clearRedis(msg.gameId);
            }

        } else {
            console.log(response.status + "\n" + JSON.stringify(await response.text()))
        }
    } else {

        await closeBets(msg.eventId, msg.gameId);
        await clearRedis(msg.gameId);
    }
}

async function updateUsers(bets, eventId) {
    var success = false;
    try {
        await mongoClient.connect();
        const db = mongoClient.db("neubet");
        const events = db.collection("events");

        for (var userId in bets) {
            var status = await events.updateOne(
                {
                    "event_id": eventId,
                    "users.user_id": userId
                },
                {
                    "$inc": {
                        "users.$.balance": bets[userId]
                    }
                }
            );
            if (status.matchedCount == 0 && status.upsertedCount == 0) {
                console.log(`BALANCE FAILED TO UPDATE USER ${userId}, WINNINGS ${bets[userId]}`);
            }
        }
        success = true;

    } catch (err) {
        console.log(err);
        success = false;
    } finally {
        await mongoClient.close();
    }
    return success;
}

async function closeBets(eventId, gameId) {
    try {
        await mongoClient.connect();
        const db = mongoClient.db("neubet");
        const events = db.collection("events");
        var status = await events.updateOne(
            {
                "event_id": eventId,
                "games.game_id": gameId
            },
            {
                "$set": {
                    "games.$.state": "closed"
                }
            }
        )
    } catch (err) {
        console.log("Bets Close Error: " + err);
    } finally {
        await mongoClient.close();
    }
}

async function clearRedis(gameId) {
    try {
        await redisClient.connect();
        redisClient.del(`game:${gameId}:bets`);
        redisClient.del(`game:${gameId}`);

        //redisClient.HSET(`game:${gameId}`, "bets-open", "0");
    } catch (err) {
        console.log(err);
    } finally {
        await redisClient.close();
    }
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

