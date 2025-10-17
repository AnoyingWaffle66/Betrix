const express = require('express')
const app = express()
const PORT = process.env.PORT || 5000;
app.use(express.json());

var registry = {}

function validateBody(body) {
  return (
    body.url && body.url.trim() !== "" &&
    body.serviceName && body.serviceName.trim() !== "" &&
    body.gameType && body.gameType.trim() !== "" &&
    body.schemaEndpoint && body.schemaEndpoint.trim() !== ""
  );
}

function cleanRegistry() {
  for (const service in registry) {
    if (registry[service].ttl < Date.now()) {
      console.log(`deleting ${service}`);
      delete (registry[service]);
    }
  }
}

app.get("/registered", async (req, res) => {
  try {
    res.status(200).send(Object.keys(registry));
  } catch (err) {
    console.error(err);
    res.status(500).send({ error: "Internal Server Error" });
  }
});

app.get("/registered/:serviceName", async (req, res) => {
  try {
    var serviceName = req.params.serviceName;
    if (!(serviceName in registry)) {
      res.status(404).send({ error: "Service not found" });
      return;
    } else {
      service = registry[serviceName];
      res.status(200).send(service);
    }
  } catch (err) {
    console.error(err);
    res.status(500).send({ error: "Internal Server Error" });
  }
});

app.get("/registered/:serviceName/url", async (req, res) => {
  try {
    var serviceName = req.params.serviceName;
    if (!(serviceName in registry)) {
      res.status(404).send({ error: "Service not found" });
      return;
    } else {
      service = registry[serviceName];
      res.status(200).send(service.url);
    }
  } catch (err) {
    console.error(err);
    res.status(500).send({ error: "Internal Server Error" });
  }
});

app.get("/registered/:serviceName/schema", async (req, res) => {
  try {
    var serviceName = req.params.serviceName;
    if (!(serviceName in registry)) {
      res.status(404).send({ error: "Service not found" });
      return;
    } else {
      service = registry[serviceName];
      res.status(200).send(service.schemaEndpoint);
    }
  } catch (err) {
    console.error(err);
    res.status(500).send({ error: "Internal Server Error" });
  }
});

app.post("/register", async (req, res) => {
  try {
    if (!await validateBody(req.body)) {
      res.status(400).send({ error: "One or more required feilds missing" });
      return;
    }

    if (registry[req.body.serviceName]) {
      res.status(409).send({ error: "Service already registerd under that name" });
      return;
    }

    var meta = {
      url: req.body.url,
      gameType: req.body.gameType,
      schemaEndpoint: req.body.schemaEndpoint,
      ttl: Date.now() + (15 * 1000)
    };
    registry[req.body.serviceName] = meta;

    res.status(200).send("ok");
  } catch (err) {
    console.error(err);
    res.status(500).send({ error: "Internal Server Error" });
  }
});

app.post("/heartbeat", (req, res) => {
  var serviceName = req.body.serviceName;
  if (!serviceName){
    res.status(400).send({error: "One or more required feilds missing"});
    return;
  }
  if (!registry[serviceName]){
    res.status(400).send({error: "Service not registerd"});
    return;
  }

  registry[serviceName].ttl = Date.now() + (15 * 1000);
  res.status(200).send("ok");
})

app.get("/health", (req, res) => {
  res.status(200).send("healthy");
});

app.listen(PORT, function (err) {
  if (err) console.log(err);
  console.log("Server listening on PORT", PORT);
  setInterval(cleanRegistry, 30000);
});
