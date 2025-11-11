'use client'
import { useAuth } from "/hooks/useAuth"

export function AuthWrap({children}){
    useAuth();
    return <>{children}</>;
}