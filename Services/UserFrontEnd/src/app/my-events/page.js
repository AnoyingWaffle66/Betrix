'use client'

import { useEffect, useState } from "react";
import { useRouter } from 'next/navigation';
import Cookies from "js-cookie";

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

async function getEvents() {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];

    const url = `${BACKEND_URL}/my-events`
    const res = await fetch(url, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`
        }
    });
    const data = await res.json();
    return data;
}


export default function MyEvents() {
    const router = useRouter();
    const [events, setEvents] = useState(null);

    useEffect(() => {
        getEvents().then(setEvents).catch(console.error);
    }, []);

    if (!events) return <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl my-10">Loading...</h1>

    const makeCurrentEvent = (e) => {
        var eventId = e.target.value

        const cookieOptions = { secure: true, sameSite: 'Strict' };
        Cookies.set('currentEventId', eventId, cookieOptions);
        router.push("/event");
    }

    return (
        <div>
            <span className="flex justify-center items-center m-10">
                <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Your Events</h1>
            </span>

            <div className="container flex flex-col justify-center items-center mx-auto space-y-5" >
                {events.map((e, index) => (
                    <div key={index} className="container flex flex-col justify-center items-start mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                        <h2 className="text-betrixGreen text-3xl">{e.name}</h2>
                        <p className="">{e.description}</p>
                        <button className="text-black bg-betrixGreen py-2 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={e.event_id} onClick={makeCurrentEvent}>Go To event</button>
                    </div>
                ))}

            </div>
        </div>
    )
}
