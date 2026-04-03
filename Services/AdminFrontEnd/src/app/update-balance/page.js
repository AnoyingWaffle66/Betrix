'use client'

import { useEffect, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";

var BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

async function getUserData(searchParams) {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];


    const event = document.cookie
        .split('; ')
        .find(c => c.startsWith('currentEventId='))
        ?.split('=')[1];

    var url = `${BACKEND_URL}/user-data/${event}/${searchParams.get("userId")}`

    var res = await fetch(url, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });

    if (res.status === 200) {
        return await res.json();

    } else {
        console.error((await res.json()).message)
    }

}

export default function UpdateBalance() {
    const router = useRouter();
    const searchParams = useSearchParams()
    const [user, setUser] = useState();
    const [amount, setAmount] = useState("");
    const [error, setError] = useState("");

    useEffect(() => {
        getUserData(searchParams).then(setUser).catch(console.error);
    }, []);

    if (!user) {
        return (
            <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl my-10">
                Loading...
            </h1>
        )
    }

    const updateBalance = async (type) => {
        const changeAmount = Number(amount);

        if (!amount || changeAmount <= 0) {
            setError("Please enter a positive amount");
            return;
        }

        if (type === "reduce" && user.balance - changeAmount < 0) {
            setError("Cannot reduce balance below 0");
            return;
        }

        setError("");

        try {
            const token = document.cookie
                .split("; ")
                .find(c => c.startsWith("jwt="))
                ?.split("=")[1];

            const event = document.cookie
                .split('; ')
                .find(c => c.startsWith('currentEventId'))
                ?.split("=")[1];



            const url = `${BACKEND_URL}/update-balance/${event}`;

            const body = {
                UserId: user.user_id,
                BalanceChangeAmount: type === "add" ? changeAmount : -changeAmount
            };

            const result = await fetch(url, {
                method: "PATCH",
                headers: {
                    "Authorization": `Bearer ${token}`,
                    "Content-Type": "application/json"
                },
                body: JSON.stringify(body)
            });

            if (result.status === 200) {
                user.balance = user.balance + (type === "add" ? changeAmount : -changeAmount);
                setAmount("");
            } else if (result.status === 401) {
                const data = await result.json();
                setError(data?.message || "Unauthorized");
            } else {
                setError("Failed to update balance");
            }
        } catch (err) {
            console.error(err);
            setError("Failed to update balance due to network error");
        }
    };

    return (
        <div>
            <span className="flex justify-center items-center m-10">
                <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">User Data</h1>
            </span>

            <div className="container flex flex-col justify-center items-start mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                <h2 className="text-betrixGreen text-3xl self-center">{user.username.toUpperCase()}</h2>

                <div>
                    <p><span className="text-betrixGreen">First Name:</span> {user.firstName}</p>
                    <p><span className="text-betrixGreen">Last Name:</span> {user.lastName}</p>
                    <p><span className="text-betrixGreen">Username:</span> {user.username}</p>
                    <p><span className="text-betrixGreen">User ID:</span> {user.user_id}</p>
                </div>

                <div className="w-full text-center">
                    <h3 className="text-betrixLightGray text-xl">Current Balance</h3>
                    <p className="text-betrixGreen text-4xl font-bold">${user.balance}</p>
                </div>

                <h2 className="text-betrixGreen text-2xl self-center">Adjust Balance</h2>

                <div className="w-full space-y-4">
                    <div>
                        <label className="block text-sm font-semibold text-white mb-1">Amount</label>
                        <input
                            type="number"
                            min="0"
                            value={amount}
                            onChange={(e) => setAmount(e.target.value)}
                            className="w-full px-4 py-2 border border-betrixLightGray bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-betrixGreen"
                            placeholder="Enter amount"
                        />
                    </div>

                    <div className="flex items-center justify-between space-x-4">
                        <button className="bg-betrixGreen hover:bg-betrixBrightGreen transition px-3 py-2 rounded-sm text-sm sm:text-base cursor-pointer text-black w-full" onClick={() => updateBalance("add")}>Add Balance</button>
                        <button className="bg-betrixRed hover:bg-betrixBrightRed transition px-3 py-2 rounded-sm text-sm sm:text-base cursor-pointer text-black w-full" onClick={() => updateBalance("reduce")}>Reduce Balance</button>
                    </div>
                    <button className="bg-betrixGreen hover:bg-betrixBrightGreen transition px-3 py-2 rounded-sm text-sm sm:text-base cursor-pointer text-black w-full" onClick={() => { router.push("/event") }}>Back to Event</button>
                </div>
            </div>
        </div>
    );
}