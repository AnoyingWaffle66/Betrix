'use client'

import { useState } from 'react';
import { useRouter } from 'next/navigation'

export default function Home() {
  const router = useRouter();

  const redirect = (e) => {
    var value = e.target.value;
    router.push(value);
  }

  return (
    <div>
      <span className="flex justify-center items-center m-10">
        <h1 className="text-betrixGreen text-center xl:text-8xl lg:text-6xl sm:text-4xl text-2xl">Welcome to Betrix</h1>
      </span>
      <div className="flex flex-col space-y-5 justify-center items-center my-10 mx-auto w-7/24">
        <button className="bg-betrixGreen hover:bg-betrixBrightGreen transition py-5 w-full rounded-lg xl:text-6xl lg:text-4xl sm:text-2xl text-lg cursor-pointer" value="/my-events" onClick={redirect}>My Events</button>
      </div>
      <div className="flex flex-col space-y-5 justify-center items-center my-10 mx-auto w-7/24">
        <button className="bg-betrixGreen hover:bg-betrixBrightGreen transition py-5 w-full rounded-lg xl:text-6xl lg:text-4xl sm:text-2xl text-lg cursor-pointer" value="/users" onClick={redirect}>Users</button>
      </div>
    </div>

  );
}
