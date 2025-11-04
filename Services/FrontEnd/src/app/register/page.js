'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

export default function RegisterPage() {
    const [firstName, setFirstName] = useState('');
    const [lastName, setLastName] = useState('');
    const [username, setUsername] = useState('');
    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');
    const [confirmPassword, setConfirmPassword] = useState('');
    const [error, setError] = useState('');
    const [emailError, setEmailError] = useState('');
    const [passwordError, setPasswordError] = useState('');
    const [passwordMatchError, setPasswordMatchError] = useState('');
    const router = useRouter();

    const validateForm = () => {
        let isValid = true;
        setEmailError('');
        setPasswordError('');
        setPasswordMatchError('');

        // Email domain validation (must belong to neumont.edu or student.neumont.edu)
        const emailDomainRegex = /^[a-zA-Z0-9._%+-]+@(neumont\.edu|student\.neumont\.edu)$/;
        if (!emailDomainRegex.test(email)) {
            setEmailError('Please provide a valid Neumont email address (neumont.edu or student.neumont.edu).');
            isValid = false;
        }

        // Password regex validation (must have at least 1 lowercase, 1 uppercase, 1 digit, and be at least 8 characters long)
        const passwordRegex = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*\W).{8,}$/;
        if (!passwordRegex.test(password)) {
            setPasswordError('Password must be at least 8 characters long, contain at least one lowercase letter, one uppercase letter, one special character, and one number.');
            isValid = false;
        }

        // Confirm Password validation (must match the first password)
        if (password !== confirmPassword) {
            setPasswordMatchError('Passwords do not match. Please ensure both passwords are the same.');
            isValid = false;
        }

        return isValid;
    };

    const handleSubmit = async (e) => {
        e.preventDefault();

        setError('');

        // Basic validation for required fields
        if (!firstName || !lastName || !username || !email || !password || !confirmPassword) {
            setError('Please fill in all fields.');
            return;
        }

        if (!validateForm()) {
            return;
        }

        try {
            var url = new URL("/user/register", BACKEND_URL);
            const response = await fetch(url, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify({
                    firstName,
                    lastName,
                    username,
                    email,
                    password,
                }),
            });

            if (!response.ok) {
                // Handle specific backend errors
                if (response.status === 409) {
                    setError('The username or email is already in use. Please choose another one.');
                } else if (response.status === 422) {
                    setError('The email address format is invalid according to our records. Please check the format and try again.');
                } else {
                    setError('Registration failed. Please try again later.');
                }
                return;
            }

            // If registration is successful, proceed to the login page
            router.push('/signin');
        } catch (err) {
            setError(err.message);
        }
    };

    return (
        <div className="flex justify-center items-center min-h-screen">
            <div className="bg-neuGrey p-8 rounded-lg shadow-xl max-w-md w-full space-y-6">
                <div className="text-center">
                    <h2 className="text-3xl font-bold text-neuYellow mb-4">Register</h2>
                    {error && <p className="text-red-500 text-center mb-4">{error}</p>}
                </div>

                <form onSubmit={handleSubmit} className="space-y-4">
                    <div>
                        <label htmlFor="firstName" className="block text-sm font-semibold text-white">First Name</label>
                        <input
                            type="text"
                            id="firstName"
                            value={firstName}
                            onChange={(e) => setFirstName(e.target.value)}
                            className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-neuYellow"
                            placeholder="Enter your first name"
                            required
                        />
                    </div>

                    <div>
                        <label htmlFor="lastName" className="block text-sm font-semibold text-white">Last Name</label>
                        <input
                            type="text"
                            id="lastName"
                            value={lastName}
                            onChange={(e) => setLastName(e.target.value)}
                            className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-neuYellow"
                            placeholder="Enter your last name"
                            required
                        />
                    </div>

                    <div>
                        <label htmlFor="username" className="block text-sm font-semibold text-white">Username</label>
                        <input
                            type="text"
                            id="username"
                            value={username}
                            onChange={(e) => setUsername(e.target.value)}
                            className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-neuYellow"
                            placeholder="Enter your username"
                            required
                        />
                    </div>

                    <div>
                        <label htmlFor="email" className="block text-sm font-semibold text-white">Email</label>
                        <input
                            type="email"
                            id="email"
                            value={email}
                            onChange={(e) => setEmail(e.target.value)}
                            className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-neuYellow"
                            placeholder="Enter your email"
                            required
                        />
                        {emailError && <p className="text-red-500 text-sm">{emailError}</p>}
                    </div>

                    <div>
                        <label htmlFor="password" className="block text-sm font-semibold text-white">Password</label>
                        <input
                            type="password"
                            id="password"
                            value={password}
                            onChange={(e) => setPassword(e.target.value)}
                            className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-neuYellow"
                            placeholder="Enter your password"
                            required
                        />
                        {passwordError && <p className="text-red-500 text-sm">{passwordError}</p>}
                    </div>

                    <div>
                        <label htmlFor="confirmPassword" className="block text-sm font-semibold text-white">Confirm Password</label>
                        <input
                            type="password"
                            id="confirmPassword"
                            value={confirmPassword}
                            onChange={(e) => setConfirmPassword(e.target.value)}
                            className="w-full px-4 py-2 border border-gray-700 bg-white text-black rounded-md focus:outline-none focus:ring-2 focus:ring-neuYellow"
                            placeholder="Confirm your password"
                            required
                        />
                        {passwordMatchError && <p className="text-red-500 text-sm">{passwordMatchError}</p>}
                    </div>

                    <div className="mt-6">
                        <button
                            type="submit"
                            className="w-full bg-neuYellow text-black py-2 rounded-md hover:bg-yellow-500 transition"
                        >
                            Register
                        </button>
                    </div>
                </form>

                <div className="mt-4 text-center">
                    <p className="text-sm text-white">
                        Already have an account?{' '}
                        <a href="/signin" className="text-neuYellow hover:text-yellow-500">Sign In</a>
                    </p>
                </div>
            </div>
        </div>
    );
}