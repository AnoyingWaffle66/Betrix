'use client'
import Link from 'next/link';
import Image from 'next/image'
import { usePathname } from 'next/navigation';
import { useRouter } from 'next/navigation';
import { handleLogout } from '/hooks/useAuth';
import Cookies from "js-cookie";

export default function Header() {
    const router = useRouter();
    const pathname = usePathname();

    const isOnUnAuthed = ['/register', '/signin'].includes(pathname);

    return (
        <header>
            <nav className="bg-neuGrey w-full flex items-center justify-between px-6 py-4">
                <Link href="/">
                    <div className="flex items-center space-x-3 ">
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
                <div>
                    {isOnUnAuthed ? (
                        <ul className="flex space-x-6 justify-center">
                            <li>
                                <Link href="/signin" className="text-white text-xl sm:text-md hover:text-neuYellow transition duration-200">Sign In</Link>
                            </li>
                            <li>
                                <Link href="/register" className="text-white text-xl sm:text-md hover:text-neuYellow transition duration-200">Register</Link>
                            </li>
                        </ul>
                    ) : (
                        <ul className="flex space-x-6 justify-center">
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

                        </ul>
                    )}
                </div>
            </nav>
        </header>
    )
}