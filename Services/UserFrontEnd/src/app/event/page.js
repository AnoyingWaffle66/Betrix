'use client'

import { useEffect, useState } from "react";
import { useRouter } from 'next/navigation';
import Cookies from "js-cookie";

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

async function getGames() {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];

    const event = document.cookie
        .split('; ')
        .find(c => c.startsWith('currentEventId'))
        ?.split("=")[1];

    const url = `${BACKEND_URL}/games/${event}`
    const res = await fetch(url, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });
    if (res.status == 404) {
        return 404;
    }
    const data = await res.json();

    return data;
}

async function getGameData() {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];

    const event = document.cookie
        .split('; ')
        .find(c => c.startsWith('currentEventId'))
        ?.split("=")[1];

    const url = `${BACKEND_URL}/my-event-data/${event}`
    const res = await fetch(url, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });

    if (res.status != 200 && res.status != 204) return res.status;

    var data = await res.json();
    return data;

}

async function getAllData() {
    var games = await getGames();
    var userData = await getGameData()

    return [games, userData];
}

export default function Event() {
    const router = useRouter();
    const [allData, setData] = useState(null);


    useEffect(() => {
        getAllData().then(setData).catch(console.error);
    }, []);

    const goToGame = (e) => {
        var [gameId, gameType] = e.target.value.split(':');
        router.push(`/game?gameId=${gameId}&gameType=${gameType}`);
    }

    if (!allData) return <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl my-10">Loading...</h1>

    if (typeof (allData[1]) == "number") {
        switch (allData[1]) {
            case 409: router.push("/my-events"); break;
            case 404: router.push("/my-events"); break;
            case 401: {
                Cookies.remove("jwt");
                router.push("/signin");
                break;
            }
        }
    }

    if (allData[0] == 404) {
        return (
            <div>
                <span className="flex justify-center items-center m-10">
                    <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Event Could Not Be Found</h1>
                </span>
                <div className="container flex flex-col justify-center items-center mx-auto space-y-5">
                    <p className="text-center text-white text-xl">No Current Games</p>
                </div>
            </div>
        );
    }

    return (
        <div>
            <span className="flex justify-center items-center m-10">
                <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Event Data</h1>
            </span>
            <div className="container flex flex-col justify-center items-center mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                <h2 className="text-betrixGreen text-3xl">{allData[1].name.toUpperCase()}</h2>
                <h3 className="text-white text-xl">{allData[1].description}</h3>
                <h3 className="text-white text-xl">Your Current Balance: ${allData[1].balance}</h3>

            </div>

            <span className="flex justify-center items-center m-10">
                <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Event Games</h1>
            </span>

            <div className="container flex flex-col justify-center items-center mx-auto space-y-5" >
                {allData[0].map((g, index) => (
                    <div key={index} className="container flex flex-col justify-center items-start mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                        <h2 className="text-betrixGreen text-3xl">{g.game_name.toUpperCase()}</h2>
                        <p className="">{g.game_description}</p>
                        <h3 className="my-1">Rules:</h3>
                        <p className="">{g.game_rules}</p>
                        <button className="text-black bg-betrixGreen hover:bg-betrixBrightGreen transition py-2 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={g.game_id + ":" + g.game_type} onClick={goToGame}>Go To Game</button>
                    </div>
                ))}

            </div>
        </div>

    )
}
