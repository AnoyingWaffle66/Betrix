'use client'

import { useRouter } from 'next/navigation'
import { useState, useEffect } from 'react'
import FormGenerator from '../components/formGenerator'

var BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL

async function getGames() {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];

    var url = `${BACKEND_URL}/games`
    var res = await fetch(url, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });

    if (res.status === 200) {
        var data = await res.json();
        return data;
    }
}

export default function AddGame() {
    const router = useRouter();
    const [games, setGames] = useState(null)
    const [newGameSchema, setNewGameSchema] = useState(null);

    useEffect(() => {
        getGames().then(setGames).catch(console.error);
    }, [])

    const generateSchema = async (e) => {
        var gameType = (e.target.value);
        var url = `${BACKEND_URL}/schema/create-game/${gameType}`

        const token = document.cookie
            .split('; ')
            .find(c => c.startsWith('jwt='))
            ?.split('=')[1];

        var res = await fetch(url, {
            method: "GET",
            headers: {
                'Authorization': `Bearer ${token}`,
                "Content-type": "application/json"
            }
        });

        if (res.status === 200) {
            var data = await res.json();

            const event = document.cookie
                .split('; ')
                .find(c => c.startsWith('currentEventId'))
                ?.split("=")[1];

            var actionURL = `${BACKEND_URL}/create-game/${event}/${gameType}`
            setNewGameSchema([data, gameType, actionURL]);
        } else {
            console.log(err);
        }

    }

    if (!games) {
        return (
            <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl my-10">
                Loading...
            </h1>
        )
    }

    if (!newGameSchema) {
        return (
            <div>
                <span className="flex justify-center items-center m-10">
                    <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Add Game</h1>
                </span>
                <div className="container flex flex-col justify-center items-center mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                    <h1 className="text-betrixGreen text-center xl:text-4xl lg:text-2xl sm:text-xl text-md">Select Game Type</h1>
                    {games.map((g, index) => (
                        <button key={index} className="text-black bg-betrixGreen hover:bg-betrixBrightGreen transition py-2 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={g} onClick={generateSchema}>{g}</button>
                    ))}
                </div>

            </div>
        )
    }

    return (
        <div className="space-y-6">
            <span className="flex justify-center items-center m-10">
                <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Add Game</h1>
            </span>
            <div className="container flex flex-col justify-center items-center mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                <h1 className="text-betrixGreen text-center xl:text-4xl lg:text-2xl sm:text-xl text-md">Select Game Type</h1>
                {games.map((g, index) => (
                    <button key={index} className="text-black bg-betrixGreen hover:bg-betrixBrightGreen transition py-2 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={g} onClick={generateSchema}>{g}</button>
                ))}
            </div>

            <div className="container flex flex-col justify-center items-center mx-auto space-y-5">
                <div className="flex flex-col justify-center items-start mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                    <FormGenerator
                        formTitle={`NEW ${newGameSchema[1]}`}
                        schema={newGameSchema[0]}
                        actionURL={newGameSchema[2]}
                        finalAction={() => {router.push("/event")}}
                    />
                </div>
            </div>

        </div>
    )

}