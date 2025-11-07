'use client'

import { useEffect, userEffect, useState } from 'react';
import { useRouter } from 'next/navigation';
import { useSearchParams } from "next/navigation";

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

async function getGame(gameType, gameId) {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];

    const event = document.cookie
        .split('; ')
        .find(c => c.startsWith('currentEventId'))
        ?.split("=")[1];

    var schemaUrl = new URL(`/user/bet-schema/${event}/${gameId}`, BACKEND_URL);
    const schemaRes = await fetch(schemaUrl, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });



    console.log(schemaRes.status);
    var schema = (schemaRes.status === 200) ? await schemaRes.json() : 404;
    console.log(schema);

    return schema;
}


export default function game() {
    const router = useRouter();
    const searchParams = useSearchParams();
    const gameId = searchParams.get("gameId");
    const gameType = searchParams.get("gameType");
    const [gameData, setGameData] = useState(null);

    useEffect(() => {
        getGame(gameType, gameId).then(setGameData).catch(console.error);
    }, [])

    if (!gameType || !gameId) router.push("/my-events");

    if (!gameData) return <h1 className="text-neuYellow text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl my-10">Loading...</h1>

    return (
        <h1> Hello World</h1>
    )
}