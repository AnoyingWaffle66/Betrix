'use client'

import { useEffect, useState } from "react";
import Cookies from "js-cookie";

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

async function getEvents() {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];

    const url = `${BACKEND_URL}/events`
    const res = await fetch(url, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`
        }
    });
    const data = await res.json();
    return data;
}

export default function AllEvents() {
    const [loadingEvents, setLoadingEvents] = useState({});
    const [events, setEvents] = useState(null);

    useEffect(() => {
        getEvents().then(setEvents).catch(console.error);
    }, []);

    if (!events) return <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl my-10">Loading...</h1>

    const register = async (e) => {
        var eventId = e.target.value;
        setLoadingEvents((prev) => ({ ...prev, [eventId]: true }));
        const token = document.cookie
            .split('; ')
            .find(c => c.startsWith('jwt='))
            ?.split('=')[1];

        try {
            const url = `${BACKEND_URL}/event-register/${eventId}`
            var res = await fetch(url, {
                method: "POST",
                headers: {
                    "Authorization": `Bearer ${token}`,
                    "content-type": "application/json"
                }
            })

            if (res.status === 200) {
                setEvents(prev =>
                    prev.map(ev =>
                        ev.eventId === eventId ? { ...ev, isRegistered: true } : ev
                    )
                )
            }
        } catch (err) {
            console.error(err);
            alert("Something went wrong. Please try again.");
        } finally {
            setLoadingEvents((prev) => ({ ...prev, [eventId]: false }));
        }
    }


    return (
        <div>
            <span className="flex justify-center items-center m-10">
                <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Current Open Events</h1>
            </span>

            <div className="container flex flex-col justify-center items-center mx-auto space-y-5" >
                {events.map((e, index) => (
                    <div key={index} className="container flex flex-col justify-center items-start mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                        <h2 className="text-betrixGreen text-3xl">{e.name.toUpperCase()}</h2>
                        <p className="">{e.description}{e.isRegistered}</p>
                        {e.isRegistered ? (
                            <p className="text-black bg-green-600 py-2 w-10/11 rounded-md text-xl text-center shadow-xl self-center">Already Registered</p>
                        ) : (
                            <button className="text-black bg-betrixGreen hover:bg-betrixBrightGreen transition py-2 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={e.eventId} onClick={register} disabled={loadingEvents[e.event_id]}>Register To Event</button>
                        )}
                    </div>
                ))}

            </div>
        </div>
    )

}
