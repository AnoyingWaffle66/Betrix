'use client'

import { useRouter } from "next/navigation"
import { useState } from 'react'

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

export default function CreateEvent() {
    const [eventName, setEventName] = useState('');
    const [eventDescription, setEventDescription] = useState('');
    const [startingBalance, setStartingBalance] = useState('');
    const [error, setError] = useState('');
    const router = useRouter();

    const handleSubmit = async (e) => {
        e.preventDefault();

        if (!eventName || !eventDescription || !startingBalance) {
            setError('Please Fill In All Fields');
            return;
        }

        try {
            const url = `${BACKEND_URL}/create-event`
            const token = document.cookie
                .split('; ')
                .find(c => c.startsWith('jwt='))
                ?.split('=')[1];

            const res = await fetch(url, {
                method: "POST",
                headers: {
                    'Content-Type': "application/json",
                    'Authorization': `Bearer ${token}`
                },
                body: JSON.stringify({
                    eventName: eventName,
                    eventDescription: eventDescription,
                    startingBalance: startingBalance
                })
            });

            if (res.status != 201) {
                return;
            };
            const data = await res.json();
            router.push("/my-events");
        }catch (err) {
            setError(err.message)
        }


    }

    return (
        <div className="flex justify-center items-center my-10">
            <div className="bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6">
                <div className="text-center">
                    <h2 className="text-3xl font-bold text-betrixGreen mb-4">Create Event</h2>
                    {error && <p className="text-red-500 text-center mb-4">{error}</p>}
                </div>

                <form onSubmit={handleSubmit} className="space-y-4">
                    <div>
                        <label htmlFor="eventName" className="block text-sm font-semibold text-white">Event name</label>
                        <input
                            type="text"
                            id="eventName"
                            name="eventName"
                            value={eventName}
                            onChange={(e) => setEventName(e.target.value)}
                            className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-betrixGreen"
                            placeholder="Enter a name for the Event"
                            required
                        />
                    </div>
                    <div>
                        <label htmlFor="eventDescription" className="block text-sm font-semibold text-white">Description</label>
                        <textarea
                            id="eventDescription"
                            name="eventDescription"
                            value={eventDescription}
                            onChange={(e) => setEventDescription(e.target.value)}
                            className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-betrixGreen"
                            rows={3}
                            placeholder="Enter a Description for the event"
                            required
                        />
                    </div>
                    <div>
                        <label htmlFor="startingBalance" className="block text-sm font-semibold text-white">Starting Balance</label>
                        <input
                            type="number"
                            name="startingBalance"
                            value={startingBalance}
                            onChange={(e) => setStartingBalance(e.target.value)}
                            id="startingBalance"
                            className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-betrixGreen"
                            placeholder="100"
                        />
                    </div>

                    <button
                        type="submit"
                        className="w-full bg-betrixGreen text-black py-2 rounded-md hover:bg-betrixBrightGreen transition"
                    >
                        Submit
                    </button>
                </form>
            </div>
        </div>
    )

}
