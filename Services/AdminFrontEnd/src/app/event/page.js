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

    const redirect = (e) => {
        var value = e.target.value;
        router.push(value);
    }

    const closeEvent = async (e) => {
        if (confirm("ARE YOU SURE YOU WANT TO DELETE EVENT")) {
            const token = document.cookie
                .split('; ')
                .find(c => c.startsWith('jwt='))
                ?.split('=')[1];

            const event = document.cookie
                .split('; ')
                .find(c => c.startsWith('currentEventId='))
                ?.split('=')[1];

            var url = `${BACKEND_URL}/close-event/${event}`
            var res = await fetch(url, {
                method: "PATCH",
                headers: {
                    'Authorization': `Bearer ${token}`
                }
            });

            if (res.status == 200) {
                router.push("/my-events")
            }
        }
    }

    const deleteGame = async (e) => {
        if (confirm("ARE YOU SURE YOU WNAT TO DELETE THIS EVENT")) { }
    }

    useEffect(() => {
        getAllData().then(setData).catch(console.error);
    }, []);

    useEffect(() => {
        if (!allData) return;

        if (typeof allData[1] === "number") {
            switch (allData[1]) {
                case 409:
                case 404:
                    router.push("/my-events");
                    break;
                case 401:
                    Cookies.remove("jwt");
                    router.push("/signin");
                    break;
            }
        }
    }, [allData, router]);

    const goToGame = (e) => {
        var [gameId, gameType] = e.target.value.split(':');
        const cookieOptions = { secure: true, sameSite: 'Strict' };
        Cookies.set('currentGameId', gameId, cookieOptions);
        Cookies.set('currentGameType', gameType, cookieOptions);
        router.push("/game")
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

    if (allData[1] == 404) {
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
            <div className="container flex flex-col justify-center items-stary mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                <h2 className="text-betrixGreen text-3xl self-center">{allData[1].event_name.toUpperCase()}</h2>
                <p className="text-white text-xl">{allData[1].event_description}</p>
                <p className="text-xl">User Starting Balance: ${allData[1].starting_balance}</p>
                <h2 className="text-betrixGreen text-2xl self-center">Registered Users</h2>
                {allData[1].users.map((u, index) => (
                    <div key={index}>
                        <p><span className="text-betrixGreen">Name:</span> {u.name}</p>
                        <p><span className="text-betrixGreen">ID:</span> {u.user_id}</p>
                        <div className="flex items-center justify-between">
                            <p>
                                <span className="text-betrixGreen">Current Balance</span> ${u.balance}
                            </p>
                            <button className="bg-betrixGreen hover:bg-betrixBrightGreen transition px-3 py-1 rounded-sm text-sm sm:text-base cursor-pointer text-black" onClick={() => router.push(`update-balance?userId=${u.user_id}`)}>Change Balance
                            </button>
                        </div>
                    </div>
                ))}
            </div>


            <span className="flex justify-center items-center m-10">
                <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Manage Event</h1>
            </span>

            <div className="container flex flex-col justify-center items-center mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6">
                <button className="bg-betrixGreen hover:bg-betrixBrightGreen transition py-5 w-10/11 rounded-lg xl:text-4xl lg:text-2xl sm:text-xl text-sm cursor-pointer" value="/add-admins" onClick={redirect}>Add Admins</button>
                <button className="bg-betrixGreen hover:bg-betrixBrightGreen transition py-5 w-10/11 rounded-lg xl:text-4xl lg:text-2xl sm:text-xl text-sm cursor-pointer" value="/add-game" onClick={redirect}>Add Game</button>
                <button className="bg-red-600 py-5 w-10/11 rounded-lg xl:text-4xl lg:text-2xl sm:text-xl text-sm cursor-pointer" onClick={closeEvent}>Close Event</button>
            </div>

            <span className="flex justify-center items-center m-10">
                <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Event Games</h1>
            </span>

            <div className="container flex flex-col justify-center items-center mx-auto space-y-5" >
                {allData[0].map((g, index) => (
                    <div key={index} className="container flex flex-col justify-center items-start mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                        <h2 className="text-betrixGreen text-3xl">{g.game_name.toUpperCase()}</h2>
                        <p className="text-betrixGreen">ID: {g.game_id}</p>
                        <p className="text-betrixGreen">TYPE: {g.game_type}</p>
                        <p className="">{g.game_description}</p>
                        <h3 className="my-1">Rules:</h3>
                        <p className="">{g.game_rules}</p>
                        <button className="text-black bg-betrixGreen hover:bg-betrixBrightGreen transition py-2 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={g.game_id + ":" + g.game_type} onClick={goToGame}>Go To Game</button>
                        <button className="text-black bg-red-500 py-2 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={g.game_id} onClick={deleteGame}>Delete Game</button>
                    </div>
                ))}

            </div>
        </div>

    )
}
