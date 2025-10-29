const zmq = require("zeromq");
const PORT = process.env.PORT || 3000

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

