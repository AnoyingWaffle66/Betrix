
'use client';

import { useAuth } from "/hooks/useAuth";
import { usePathname } from 'next/navigation';

export function AuthWrap({ children }) {
    const { loading, userValid } = useAuth();
    const pathname = usePathname();

    const publicRoutes = ['/signin', '/register'];
    const isPublic = publicRoutes.includes(pathname);

    if (loading) return null;
    
    if (!userValid && !isPublic) return null;

    return <>{children}</>;
}
