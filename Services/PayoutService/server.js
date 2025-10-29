const zmq = require("zeromq");
const PORT = process.env.PORT || 3000

async function run() {
    const sock = new zmq.Pull();

    await sock.bind(`tcp://*:${PORT}`);
    console.log(`Listener on port ${PORT}`);

    for await (const [msg] of sock) {
        console.log(msg.ToJson());
    }
}

run().catch(console.log);

