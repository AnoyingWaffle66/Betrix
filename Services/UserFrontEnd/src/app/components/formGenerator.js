'use client'

import { useState } from "react"

import { useRouter } from 'next/navigation';
const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL

export default function formGenerator({ schema, formTitle, actionURL, finalAction }) {
    const [formData, setFormData] = useState({});
    const [error, setError] = useState(null);
    const [success, setSuccess] = useState(null);
    const [loading, setLoading] = useState(false);
    const router = useRouter()

    var inputLines = [];

    const getInputBox = (type, name, placeholder, required) => {

        const handleChange = (e) => {
            setFormData(prev => ({
                ...prev,
                [name]: e.target.value
            }));
        };
        const commonClasses = "w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-neuYellow";
        if (type == "number" || type == "integer") {
            return (
                <input
                    type="number"
                    id={name}
                    step={type == "integer" ? 1 : 0.1}
                    name={name}
                    placeholder={placeholder}
                    className={commonClasses}
                    required={required}
                    onChange={handleChange}
                />
            )
        } else if (type == "string") {
            return (
                <input
                    type="text"
                    id={name}
                    name={name}
                    className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-neuYellow"
                    placeholder={placeholder}
                    required={required}
                    onChange={handleChange}
                />
            )
        } else {
            return (
                <input
                    type="textarea"
                    id={name}
                    name={name}
                    className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-neuYellow"
                    placeholder={placeholder}
                    required={required}
                    onChange={handleChange}
                />
            )
        }
    }

    for (var line of schema) {
        var lines = {};

        lines.label = (<label htmlFor={line.field} className="block text-md font-semibold text-white">{line.displayName}</label>);
        lines.input = getInputBox(line.type, line.field, line.placeholder, line.required);

        inputLines.push(lines);
    }

    const handleSubmit = async (e) => {
        e.preventDefault();
        setError(null);
        setSuccess(null);

        for (const field of schema) {
            if (field.required && !formData[field.field]) {
                setError(`Field "${field.displayName}" is required.`);
                return;
            }

            if (field.type.startsWith("key-value pair")) {
                try {
                    var data = formData[field.field];
                    var dataJson = JSON.parse(data);
                    var type = field.type.match(/\(\s*([a-zA-Z0-9_]+)\s*,\s*([a-zA-Z0-9_]+)\s*\)/);

                    for (var key in dataJson) {
                        if (!dataJson.hasOwnProperty(key)) continue;

                        var value = dataJson[key];

                        if (type[1] == "integer" || type[1] == "number") parseInt(key);
                        else if (type[1] == "boolean") Boolean(key);

                        if (type[2] == "integer" || type[2] == "number") parseInt(value);
                        else if (type[2] == "boolean") Boolean(value);
                    }

                    formData[field.field] = dataJson;

                } catch (err) {
                    setError(`Invalid Data at ${field.displayName}`);
                    console.log(err);
                }

                var url = new URL(actionURL, BACKEND_URL);
                console.log(url);

            }
        }

        const token = document.cookie
            .split('; ')
            .find(c => c.startsWith('jwt='))
            ?.split('=')[1];

        var url = new URL(actionURL, BACKEND_URL);
        console.log(url);
        const body = { ...formData }
        console.log(JSON.stringify(body));

        try {
            var res = await fetch(url, {
                method: "POST",
                headers: {
                    'Authorization': `Bearer ${token}`,
                    "Content-type": "application/json"
                },
                body: JSON.stringify(body)
            });

            if (res.status < 200 || res.status > 299) {
                if (res.status == 409) {
                    setError(`${await res.text()}`);
                } else if (res.status == 404) {
                    router.push("/my-events");
                } else if (res.status == 400) {
                    setError("Invalid Entry");
                } else {
                    setError("Something went wrong. Please try again later")
                }
            } else {
                var data;
                try {
                    data = await res.json();
                } finally {
                    finalAction(data);
                }
            }

        } catch (err) {
            console.log(err);
        }


    }

    return (
        <div className="w-full max-w-md mx-auto">
            <div className="text-center">
                <h2 className="text-3xl font-bold text-neuYellow mb-4">{formTitle}</h2>
            </div>
            {error && <p className="text-red-500 mt-2">{error}</p>}
            <form onSubmit={handleSubmit} className="space-y-4 w-auto">
                {inputLines.map((l, index) => (

                    <div key={index}>
                        {l.label}
                        {l.input}
                    </div>
                ))}

                <button
                    type="submit"
                    className="w-full bg-neuYellow text-black py-2 rounded-md hover:bg-yellow-500 transition"
                >
                    Submit
                </button>
            </form>
        </div>
    )

}