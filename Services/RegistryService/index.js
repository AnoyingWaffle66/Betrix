const express = require('express')
const app = express()
const PORT = process.env.PORT || 5000;
app.use(express.json());

var registry = {}

function validateBody(body){
  console.log(body);
  return (!body.url || !body.serviceName || !body.gameType || !body.schemaEndpoint) ? false : true;
}

function cleanRegistry(){
  for (const service in registry) {
    if (registry[service].ttl < Date.now()){
      console.log(`deleting ${service}`);
      delete(registry[service]);
    }
  }
}

app.post("/register", async (req, res) => {
  if (!await validateBody(req.body)){
    res.status(400).send({error: "One or more required feilds missing"});
    return;
  }
  
  if (registry[req.body.serviceName]){
    res.status(409).send({error: "Service already registerd under that name"})
    return;
  }

  var meta = {
    url:req.body.url,
    gameType:req.body.gameType,
    schemaEndpoint:req.body.schemaEndpoint,
    ttl: Date.now() + (15 * 1000)
  }
  registry[req.body.serviceName] = meta
    
  res.status(200).send("ok");
  
});

app.post("/heartbeat", (req, res) => {
  if (!req.serviceName){
    res.status(400).send({error: "One or more required feilds missing"});
    return;
  }
  console.log(registry, req.serviceName, registry[req.serviceName]);
  if (!registry[req.serviceName]){
    res.status(400).send({error: "Service not registerd"});
    return;
  }

  registry[req.serviceName][ttl] = Date.now() + (20 * 1000);
  res.status(200).send("ok");
})

app.get("/registered", async (req, res) => {
  res.status(200).send(Object.keys(registry));
})

app.get("/health", (req, res) => {
  res.status(200).send("healthy");
})

app.listen(PORT, function (err) {
  if (err) console.log(err);
  console.log("Server listening on PORT", PORT);
  setInterval(cleanRegistry, 10000);
});
