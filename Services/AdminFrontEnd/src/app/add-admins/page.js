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


    const addAdmin = async (e) => {
        var adminId = e.target.value;
        if (!confirm(`Are you sure you want to add admin:${adminId} to Event?`));
        setLoadingAdmins((prev) => ({ ...prev, [adminId]: true }));
        const token = document.cookie
            .split('; ')
            .find(c => c.startsWith('jwt='))
            ?.split('=')[1];

        const eventId = document.cookie
            .split('; ')
            .find(c => c.startsWith('currentEventId'))
            ?.split('=')[1];

        try {
            const url = `${BACKEND_URL}/add-admin/${eventId}/${adminId}`
            var res = await fetch(url, {
                method:"PATCH",
                headers: {
                    "Authorization": `Bearer ${token}`,
                    "content-type": "application/json"
                }
            });

            if (res.status === 200) {
                /*
                setAdmins(prev =>
                    prev.map(a =>
                        a.userId === adminId ? { ...a} : a
                    )
                )
                */
                setEventAdmins((prev) => [...prev, adminId]);
            } else if (res.status === 401) {
                router.push("/");
            }
        } catch (err) {
            console.error(err);
            alert("somthing went wrong. Please try again.");
        } finally {
            setLoadingAdmins((prev) => ({ ...prev, [adminId]: false}));
        }
    }




    if (!admins) {
            return (
                <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl my-10">
                    Loading...
                </h1>
            );
        }

        return (
            <div>
                <span className="flex justify-center items-center m-10">
                    <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Add Admins</h1>
                </span>

                <div className="container flex flex-col justify-center items-center mx-auto space-y-5" >
                    {admins.map((a, index) => (
                        <div key={index} className="container flex flex-col justify-center items-start mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                            <h2 className="text-betrixGreen text-3xl">{a.firstName} {a.lastName}</h2>
                            <p className="my-0"><span className="text-betrixGreen">Username:</span> {a.username}</p>
                            <p className="my-0"><span className="text-betrixGreen">Email:</span> {a.email}</p>
                            <p className="my-0"><span className="text-betrixGreen">ID:</span> {a.userId}</p>
                            {eventAdmins.find(ea => ea == a.userId) != null?(
                                <div></div>
                            ) : (
                                <button className="text-black bg-betrixGreen hover:bg-betrixBrightGreen transition py-2 mt-5 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={a.userId} onClick={addAdmin} disabled={loadingAdmins[a.userId]}>Add Admin</button>
                            )}
                        </div>
                    ))}
                </div>
            </div>
        )
    }