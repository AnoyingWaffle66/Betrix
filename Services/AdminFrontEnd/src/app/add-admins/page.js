'use client'

import { useState, useEffect } from "react";
import { useRouter } from "next/navigation";

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

async function getAdmins() {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];

    var url = `${BACKEND_URL}/sys-admins`
    var adminRes = await fetch(url, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });

    var data = await adminRes.json();
    return data;
}

async function getEventAdmins() {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];

    const eventId = document.cookie
        .split('; ')
        .find(c => c.startsWith('currentEventId'))
        ?.split('=')[1];

    var url = `${BACKEND_URL}/event-admins/${eventId}`;
    var adminIds = await fetch(url, {
        method: "GET",
        headers: { 
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });

    var data = await adminIds.json();
    console.log(data);
    return data;

}

export default function AddAdmins() {
    const router = useRouter();
    const [loadingAdmins, setLoadingAdmins] = useState({});
    const [admins, setAdmins] = useState(null);
    const [eventAdmins, setEventAdmins] = useState([]);
    
    useEffect(() => {
        getAdmins().then(setAdmins).catch(console.error);
        getEventAdmins().then(setEventAdmins).catch(console.error);
    }, []);
    

    if (!admins) {
        return (
            <h1 className="text-neuYellow text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl my-10">
                Loading...
            </h1>
        );
    }
    
    return (
        <div>
            <span className="flex justify-center items-center m-10">
                <h1 className="text-neuYellow text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Add Admins</h1>
            </span>

            <div className="container flex flex-col justify-center items-center mx-auto space-y-5" >
                {admins.map((a, index) => (
                    <div key={index} className="container flex flex-col justify-center items-start mx-auto bg-neuGrey p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                        <h2 className="text-neuYellow text-3xl">{a.firstName} {a.lastName}</h2>
                        <p className="my-0"><span className="text-neuYellow">Username:</span> {a.username}</p>
                        <p className="my-0"><span className="text-neuYellow">Email:</span> {a.email}</p>
                        <p className="my-0"><span className="text-neuYellow">ID:</span> {a.userId}</p>
                    {eventAdmins.find(ea => ea == a.userId) != null? (
                        <div></div>
                    ) : (
                        <div></div>
                    )}
                    </div>
                ))}
            </div>
        </div>
    )
}