'use client'

import { useRouter } from 'next/navigation';
import { useState, useEffect } from 'react';
import FormGenerator from "../components/formGenerator";

var BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

async function getGameData(e) {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];

    const event = document.cookie
        .split('; ')
        .find(c => c.startsWith('currentEventId'))
        ?.split("=")[1];

    const gameId = document.cookie
        .split('; ')
        .find(c => c.startsWith("currentGameId"))
        ?.split("=")[1];

    const gameType = document.cookie
        .split('; ')
        .find(c => c.startsWith("currentGameType"))
        ?.split("=")[1];


    const gameDataURL = `${BACKEND_URL}/game/${event}/${gameId}`
    var gameDataRes = await fetch(gameDataURL, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });

    const gameData = await gameDataRes.json();
    
    console.log(gameData);

    var schemaURL;
    var actionURL;
    var title;
    switch (gameData["state"]) {
        case "closed": {
            schemaURL = `${BACKEND_URL}/schema/open-bets/${gameType}`;
            actionURL = `${BACKEND_URL}/open-bets/${event}/${gameId}`;
            title = "Open Bets"
            break;
        }
        case "open": {
            schemaURL = `${BACKEND_URL}/schema/close-bets/${gameType}`;
            actionURL = `${BACKEND_URL}/close-bets/${event}/${gameId}`;
            title = "Close Bets"
            break;
        }
        case "paused": {
            schemaURL = `${BACKEND_URL}/schema/verify-payout/${gameType}`;
            actionURL = `${BACKEND_URL}/payout/${event}/${gameId}`;
            title = "Payout"
            break;
        }
    }

    var schemaRes = await fetch(schemaURL, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });

    const schema = await schemaRes.json();
    console.log(schema);

    return [gameData, schema, actionURL, title];

}

export default function Game() {
    const router = useRouter();
    const [gameData, setGameData] = useState(null);


    useEffect(() => {
        getGameData().then(setGameData).catch(console.error);

    }, []);

    if (!gameData) {
        return (
            <h1 className="text-neuYellow text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl my-10">
                Loading...
            </h1>
        );
    }

    const finalAction = () => window.location.reload();

    return (

        <div className="space-y-6">
            <div>
                <span className="flex justify-center items-center m-10">
                    <h1 className="text-neuYellow text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">
                        Game Data
                    </h1>
                </span>
                <div className="container flex flex-col justify-center items-center mx-auto bg-neuGrey p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                    <h2 className="text-neuYellow text-3xl">{gameData[0].game_name.toUpperCase()}</h2>
                    <h3 className="text-white text-xl">{gameData[0].game_description}</h3>
                    <h3 className="text-white text-xl self-start my-2">Rules:</h3>
                    <h4 className="text-white text-lg">{gameData[0].game_rules}</h4>
                </div>
            </div>

            <div className="container flex flex-col justify-center items-center mx-auto space-y-5">
                <div className="flex flex-col justify-center items-start mx-auto bg-neuGrey p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                    <FormGenerator
                        formTitle={gameData[3]}
                        schema={gameData[1]}
                        actionURL={gameData[2]}
                        finalAction={finalAction}
                    />
                </div>
            </div>
        </div>

    )


}