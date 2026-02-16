'use client'

import { useEffect, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import FormGenerator from "../components/formGenerator";

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

async function getGame(gameId, gameType) {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];

    const event = document.cookie
        .split('; ')
        .find(c => c.startsWith('currentEventId'))
        ?.split("=")[1];

    const schemaUrl = `${BACKEND_URL}/bet-schema/${event}/${gameId}`
    const schemaRes = await fetch(schemaUrl, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });

    if (!schemaRes.ok) return null;

    const gameUrl = `${BACKEND_URL}/game/${event}/${gameId}`
    const gameDataRes = await fetch(gameUrl, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });
    
    const betDataUrl = `${BACKEND_URL}/bet-status-info/${gameId}`
    const betDataRes = await fetch (betDataUrl, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    })

    const schema = await schemaRes.json();
    const gameData = await gameDataRes.json();
    const betData = await betDataRes.json();
    const actionURL = `${BACKEND_URL}/bet/${event}/${gameId}`
    console.log(betData)

    return [gameData, schema, actionURL, betData];
}

export default function Game() {
    const router = useRouter();
    var searchParams;
    const [gameData, setGameData] = useState(null);


    useEffect(() => {
        searchParams = new URLSearchParams(window.location.search);
        const gameId = searchParams.get("gameId");
        const gameType = searchParams.get("gameType");


        if (!gameId || !gameType) {
            router.push("/my-events");
            return;
        }

        getGame(gameId, gameType)
            .then(data => {
                if (!data) router.push("/my-events");
                else setGameData(data);
            })
            .catch(err => {
                console.error(err);
                router.push("/my-events");
            });
    }, [searchParams, router]);

    if (!gameData) {
        return (
            <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl my-10">
                Loading...
            </h1>
        );
    }

    const finalAction = () => window.location.reload();

    return (
        <div className="space-y-6">
            <div>
                <span className="flex justify-center items-center m-10">
                    <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">
                        Game Data
                    </h1>
                </span>
                <div className="container flex flex-col justify-center items-center mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                    <h2 className="text-betrixGreen text-3xl">{gameData[0].name.toUpperCase()}</h2>
                    <h3 className="text-white text-xl">{gameData[0].description}</h3>
                    <h3 className="text-white text-xl self-start my-2">Rules:</h3>
                    <h4 className="text-white text-lg">{gameData[0].rules}</h4>
                </div>
            </div>

            <div className="container flex flex-col justify-center items-center mx-auto space-y-5">
                <div className="flex flex-col justify-center items-start mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                    <FormGenerator
                        formTitle="Place Bet"
                        schema={gameData[1]}
                        actionURL={gameData[2]}
                        forUsers={gameData[3]["message"]}
                        finalAction={finalAction}
                    />
                </div>
            </div>
        </div>
    );
}
