'use client';

import { useState, useEffect } from 'react';
import { useRouter, usePathname } from 'next/navigation';
import Cookies from 'js-cookie';

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL;

export function useAuth() {
    const [loading, setLoading] = useState(true);
    const [userValid, setUserValid] = useState(false);

    if (typeof window === 'undefined') {
        return { loading: false, userValid: false };
    }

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
            setLoading(false);
            setUserValid(false);
            return;
        }

        const checkToken = async () => {
            const valid = await validateToken(token);
            if (!valid) {
                if (!onPreAutPath) {
                    router.replace('/signin');
                }
                setUserValid(false);
            } else {
                setUserValid(true)
                if (onPreAutPath) {
                    router.replace('/');
                }
            }
            setLoading(false);
        };

        checkToken();
    }, [pathname, router]);
    return { loading, userValid }
}

async function validateToken(token) {
    const url = `${BACKEND_URL}/validate`
    try {
        const res = await fetch(url, {
            method: 'GET',
            headers: {
                'Content-Type': 'application/json',
                Authorization: `Bearer ${token}`,
            }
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