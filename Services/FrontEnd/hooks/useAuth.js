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
                router.replace('/signin');
            }
            return; 
        }

        const checkToken = async () => {
            const valid = await validateToken(token);
            if (!valid) {
                if (!onPreAutPath) {
                    router.replace('/signin');
                }
            } else {
                if (onPreAutPath) {
                    router.replace('/');
                }
            }
        };

        checkToken();
    }, [pathname, router]);
}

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

export function handleLogout() {
    Cookies.remove('jwt');
    window.location.href = '/signin';
}