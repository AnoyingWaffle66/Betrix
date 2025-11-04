'use client';

import { useEffect } from 'react';
import { useRouter, usePathname } from 'next/navigation';
import Cookies from 'js-cookie';

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

export function useAuth() {
    const router = useRouter();
    const pathname = usePathname();

    useEffect(() => {
        const publicRoutes = ['/signin', '/register'];
        const onPreAutPath = publicRoutes.includes(pathname);

        const token = document.cookie
            .split('; ')
            .find(c => c.startsWith('jwt='))
            ?.split('=')[1];

        if (!token) {
            if (!onPreAutPath) {
                // If the token is not present and the user is not on a public route,
                // redirect them to /signin
                router.replace('/signin');
            }
            return; // Exit early if no token is found
        }

        const checkToken = async () => {
            const valid = await validateToken(token);
            if (!valid) {
                if (!onPreAutPath) {
                    // If the token is invalid and we're not on a public route, redirect to /signin
                    router.replace('/signin');
                }
            } else {
                if (onPreAutPath) {
                    // If the user is authorized and on a public route, redirect them to /
                    router.replace('/');
                }
            }
        };

        checkToken();
    }, [pathname, router]);
}

// Example validateToken function
async function validateToken(token) {
    const url = new URL("/user/validate", BACKEND_URL);
    try {
        const res = await fetch(url, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                Authorization: `Bearer ${token}`,
            },
        });

        return res.status === 200;
    } catch (err) {
        console.error('Error validating token', err);
        return false;
    }
}

// Function to handle logout and JWT cookie removal
export function handleLogout() {
    // Remove the JWT cookie
    Cookies.remove('jwt');
    // Redirect to /signin after removing the token
    window.location.href = '/signin';
}