'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import Cookies from 'js-cookie';

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

export default function signin() {
    const [identifier, setIdentifier] = useState('');  // Stores either email or username
    const [password, setPassword] = useState('');
    const [rememberMe, setRememberMe] = useState(false);
    const [error, setError] = useState('');
    const router = useRouter();

    const handleSubmit = async (e) => {
        e.preventDefault();

        setError('');

        if (!identifier || !password) {
            setError('Please fill in both fields.');
            return;
        }

        try {
            var url = new URL("/user/signin", BACKEND_URL);
            const response = await fetch(url, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify({
                    identifier: identifier,
                    password: password,
                    rememberMe: rememberMe
                }),
            });

            if (!response.ok) {
                throw new Error('Invalid credentials');
            }

            const token = await response.text();
            const cookieOptions = rememberMe
                ? { expires: 30, secure: true, sameSite: 'Strict' } 
                : { expires: 1, secure: true, sameSite: 'Strict' };

            Cookies.set('jwt', token, cookieOptions);

            router.push('/');
        } catch (err) {
            setError(err.message);
        }
    };

    return (
        <div className="flex justify-center items-center min-h-screen">
            <div className="bg-neuGrey p-8 rounded-lg shadow-xl max-w-md w-full space-y-6">
                <div className="text-center">
                    <h2 className="text-3xl font-bold text-neuYellow mb-4">Sign In</h2>
                    {error && <p className="text-red-500 text-center mb-4">{error}</p>}
                </div>

                <form onSubmit={handleSubmit} className="space-y-4">
                    <div>
                        <label htmlFor="identifier" className="block text-sm font-semibold text-white">Username or Email</label>
                        <input
                            type="text"
                            id="identifier"
                            name="identifier"
                            value={identifier}
                            onChange={(e) => setIdentifier(e.target.value)}
                            className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-neuYellow"
                            placeholder="Enter your username or email"
                            required
                        />
                    </div>

                    <div>
                        <label htmlFor="password" className="block text-sm font-semibold text-white">Password</label>
                        <input
                            type="password"
                            id="password"
                            name="password"
                            value={password}
                            onChange={(e) => setPassword(e.target.value)}
                            className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-neuYellow"
                            placeholder="Enter your password"
                            required
                        />
                    </div>
                    <div className="flex items-center space-x-2">
                        <input
                            type="checkbox"
                            checked={rememberMe}
                            onChange={(e) => setRememberMe(e.target.checked)} // Update the rememberMe state
                            id="rememberMe"
                            className="checkbox"
                        />
                        <label htmlFor="rememberMe" className="text-white">Remember Me</label>
                    </div>

                    <button
                        type="submit"
                        className="w-full bg-neuYellow text-black py-2 rounded-md hover:bg-yellow-500 transition"
                    >
                        Sign In
                    </button>
                </form>

                <div className="mt-4 text-center">
                    <p className="text-sm text-white">
                        Don't have an account?{' '}
                        <a href="/register" className="text-neuYellow hover:text-yellow-500">Register</a>
                    </p>
                </div>
            </div>
        </div>
    );
}