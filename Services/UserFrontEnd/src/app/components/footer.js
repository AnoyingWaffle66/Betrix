import React from 'react';

export default function Footer() {
    return (
        <footer className="bg-neuGrey text-white py-6 mt-12">
            <div className="max-w-7xl mx-auto px-6 flex flex-col md:flex-row justify-between items-center">
                {/* Branding */}
                <div className="text-center md:text-left mb-4 md:mb-0">
                    <span className="font-bold text-2xl text-neuYellow">Neubet</span>
                    <p className="text-sm text-white/70">
                        &copy; {new Date().getFullYear()} Neubet. All rights reserved.
                    </p>
                </div>

                {/* Contact Support */}
                <div className="text-center md:text-right">
                    <a
                        href="https://discord.gg/AHKARTQRfz"
                        target="_blank"
                        rel="noopener noreferrer"
                        className="text-neuYellow hover:underline font-semibold"
                    >
                        Contact Support
                    </a>
                </div>
            </div>
        </footer>
    );
}