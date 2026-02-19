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
    if (res.status != 200) return null;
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

    const redirect = (e) => {
        var value = e.target.value;
        router.push(value);
    }


        return (
            <div>
                <span className="flex justify-center items-center m-10">
                    <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Your Events</h1>
                </span>

                <div className="container flex flex-col justify-center items-center mx-auto space-y-5" >
                    {events.map((e, index) => (
                        <div key={index} className="container flex flex-col justify-center items-start mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-4 text-white">
                            <h2 className="text-betrixGreen text-3xl my-2">{e.name}</h2>
                            <p className="text-betrixGreen my-2">ID: {e.event_id}</p>
                            <p className="">{e.description}</p>
                            <div className="contianer flex flex-col">
                                <h3 className="text-betrixGreen">Admins:</h3>
                                {e.admins.map((a, index) => (
                                    <div key={index}>
                                        <p className=""><span className="text-betrixGreen">Name:</span> {a.name}</p>
                                        <p className=""><span className="text-betrixGreen">ID:</span> {a.admin_id}</p>
                                    </div>
                                ))}
                            </div>
                            <button className="text-black bg-betrixGreen hover:bg-betrixBrightGreen transition py-2 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={e.event_id} onClick={makeCurrentEvent}>Go To event</button>
                        </div>
                    ))}

                    <div className="flex flex-col space-y-5 justify-center items-center my-10 mx-auto w-7/24">
                        <button className="bg-betrixGreen hover:bg-betrixBrightGreen transition py-5 w-full rounded-lg xl:text-6xl lg:text-4xl sm:text-2xl text-lg cursor-pointer" value="/create-event" onClick={redirect}>Create Event</button>
                    </div>
                </div>
            </div>
        )
    }
