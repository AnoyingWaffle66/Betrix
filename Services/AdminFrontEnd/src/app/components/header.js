'use client'
import Link from 'next/link';
import Image from 'next/image';
import { usePathname } from 'next/navigation';
import { useState } from 'react';
import { handleLogout } from '/hooks/useAuth';

export default function Header() {
    const pathname = usePathname();
    const isOnUnAuthed = ['/register', '/signin'].includes(pathname);
    const [isOpen, setIsOpen] = useState(false);

    const desktopMenu = (
        <ul className="hidden md:flex space-x-6 justify-center">
            {isOnUnAuthed ? (
                <>
                    <li>
                        <Link href="/signin" className="text-white text-xl sm:text-md hover:text-neuYellow transition duration-200">
                            Sign In
                        </Link>
                    </li>
                    <li>
                        <Link href="/register" className="text-white text-xl sm:text-md hover:text-neuYellow transition duration-200">
                            Register
                        </Link>
                    </li>
                </>
            ) : (
                <>
                    <li>
                        <Link href="/" className="text-white xl:text-3xl md:text-xl sm:text-md hover:text-neuYellow transition duration-200">Home</Link>
                    </li>
                    <li>
                        <Link href="/my-events" className="text-white xl:text-3xl md:text-xl sm:text-md hover:text-neuYellow transition duration-200">My Events</Link>
                    </li>
                    <li>
                        <Link href="/all-events" className="text-white xl:text-3xl md:text-xl sm:text-md hover:text-neuYellow transition duration-200">All Events</Link>
                    </li>
                    <li>
                        <button
                            onClick={handleLogout}
                            className="text-white xl:text-3xl md:text-xl sm:text-md hover:text-neuYellow transition duration-200"
                        >
                            Log Out
                        </button>
                    </li>
                </>
            )}
        </ul>
    );

    const mobileMenu = (
        <ul className={`flex flex-col items-center space-y-4 mt-4 md:hidden ${isOpen ? 'block' : 'hidden'}`}>
            {isOnUnAuthed ? (
                <>
                    <li>
                        <Link href="/signin" className="text-white text-xl hover:text-neuYellow transition duration-200">
                            Sign In
                        </Link>
                    </li>
                    <li>
                        <Link href="/register" className="text-white text-xl hover:text-neuYellow transition duration-200">
                            Register
                        </Link>
                    </li>
                </>
            ) : (
                <>
                    <li>
                        <Link href="/" className="text-white text-xl hover:text-neuYellow transition duration-200">Home</Link>
                    </li>
                    <li>
                        <Link href="/my-events" className="text-white text-xl hover:text-neuYellow transition duration-200">My Events</Link>
                    </li>
                    <li>
                        <Link href="/all-events" className="text-white text-xl hover:text-neuYellow transition duration-200">All Events</Link>
                    </li>
                    <li>
                        <button
                            onClick={handleLogout}
                            className="text-white text-xl hover:text-neuYellow transition duration-200"
                        >
                            Log Out
                        </button>
                    </li>
                </>
            )}
        </ul>
    );

    return (
        <header>
            <nav className="bg-neuGrey w-full flex flex-col md:flex-row items-center justify-between px-6 py-4">
                {/* Logo + Hamburger in same flex */}
                <div className="flex items-center justify-between w-full md:w-auto">
                    <Link href="/">
                        <div className="flex items-center space-x-3">
                            <Image
                                src="/images/neubet.png"
                                alt="Casino Club Logo"
                                width={60}
                                height={60}
                            />
                            <span className="text-4xl font-bold text-neuYellow">
                                Neubet
                            </span>
                        </div>
                    </Link>

                    {/* Hamburger button for mobile */}
                    {!isOnUnAuthed && (
                        <button
                            onClick={() => setIsOpen(!isOpen)}
                            className="md:hidden text-white focus:outline-none"
                        >
                            <svg className="w-8 h-8" fill="none" stroke="currentColor" strokeWidth="2" viewBox="0 0 24 24">
                                <path strokeLinecap="round" strokeLinejoin="round" d={isOpen ? "M6 18L18 6M6 6l12 12" : "M4 6h16M4 12h16M4 18h16"} />
                            </svg>
                        </button>
                    )}
                </div>

                {/* Desktop menu */}
                {desktopMenu}

                {/* Mobile menu */}
                {mobileMenu}
            </nav>
        </header>
    );
}
