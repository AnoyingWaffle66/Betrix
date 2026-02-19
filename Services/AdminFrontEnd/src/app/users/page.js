'use client'

import { useState, useEffect } from "react";
import { useRouter } from "next/navigation";

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

async function getUsers() {
    const token = document.cookie
        .split('; ')
        .find(c => c.startsWith('jwt='))
        ?.split('=')[1];

    var url = `${BACKEND_URL}/sys-users`
    var usersRes = await fetch(url, {
        method: "GET",
        headers: {
            'Authorization': `Bearer ${token}`,
            "Content-type": "application/json"
        }
    });

    var data = await usersRes.json();
    return data;

}

export default function Users() {
    const router = useRouter();
    const [loadingUsers, setLoadingUsers] = useState({});
    const [users, setUsers] = useState(null);

    useEffect(() => {
        getUsers().then(setUsers).catch(console.error);

    }, []);



    const changeRole = async (e) => {
        var values = e.target.value.split(":");
        var userId = values[0];
        var role = values[1];
        if (!confirm(`Are you sure you want to update user:\n${userId} to ${role}`))
            setLoadingUsers((prev) => ({ ...prev, [userId]: true }));
        const token = document.cookie
            .split('; ')
            .find(c => c.startsWith('jwt='))
            ?.split('=')[1];

        try {
            const url = `${BACKEND_URL}/change-role`
            var res = await fetch(url, {
                method: "PATCH",
                headers: {
                    "Authorization": `Bearer ${token}`,
                    "content-type": "application/json"
                },
                body: JSON.stringify({
                    role: role,
                    userId: userId
                })
            })

            if (res.status === 200) {
                setUsers(prev =>
                    prev.map(us =>
                        us.userId === userId ? { ...us, role: role } : us
                    )
                )
            } else if (res.status === 401) {
                router.push("/");


            }
        } catch (err) {
            console.error(err);
            alert("Something went wrong. Please try again.");
        } finally {
            setLoadingUsers((prev) => ({ ...prev, [userId]: false }));
        }
    }

    const deleteUser = async (e) => {
        var userId = e.target.value;
        const token = document.cookie
            .split('; ')
            .find(c => c.startsWith('jwt='))
            ?.split('=')[1];

        var url = `${BACKEND_URL}/delete-user/${userId}`
        var result = await fetch(url, {
            method: "DELETE",
            headers: {
                "Authorization": `Bearer ${token}`,
                "content-type": "application/json"
            }
        });

        if (result.status === 200) window.location.reload()


    }

    if (!users) {
        return (
            <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl my-10">
                Loading...
            </h1>
        );
    }


    return (
        <div>
            <span className="flex justify-center items-center m-10">
                <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">System Users</h1>
            </span>

            <div className="container flex flex-col justify-center items-center mx-auto space-y-5" >
                {users.map((u, index) => (
                    <div key={index} className="container flex flex-col justify-center items-start mx-auto bg-betrixDarkGray p-8 rounded-lg shadow-xl max-w-md w-full space-y-6 text-white">
                        <h2 className="text-betrixGreen text-3xl">{u.firstName} {u.lastName}</h2>
                        <p className="my-0"><span className="text-betrixGreen">Username:</span> {u.username}</p>
                        <p className="my-0"><span className="text-betrixGreen">Email:</span> {u.email}</p>
                        <p className="my-0"><span className="text-betrixGreen">ID:</span> {u.userId}</p>
                        {u.role == "admin" ? (
                            <button className="text-black bg-red-500 py-2 mt-5 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={u.userId + ":user"} onClick={changeRole} disabled={loadingUsers[u.userId]}>Make User</button>
                        ) : (
                            <>
                                <button className="text-black bg-red-500 py-2 mt-5 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={u.userId} onClick={deleteUser}> Delete User </button>
                                <button className="text-black bg-betrixGreen hover:bg-betrixBrightGreen transition py-2 mt-0 w-10/11 rounded-md text-xl shadow-xl self-center cursor-pointer" value={u.userId + ":admin"} onClick={changeRole} disabled={loadingUsers[u.userId]}>Make Admin</button>
                            </>
                        )}
                    </div>
                ))}
            </div>
        </div>
    )
}