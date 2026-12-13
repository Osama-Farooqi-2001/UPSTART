import React, { useState } from "react";
import { Link } from "react-router-dom";
import { Menu, X, Rocket } from "lucide-react";
import AuthNavLink from "../../src/components/AuthNavLink";

function Header() {
  const [isOpen, setIsOpen] = useState(false);

  return (
    <header className="w-full bg-blue-950 shadow-md sticky top-0 z-50">
      <nav className="max-w-7xl mx-auto flex items-center justify-between px-6 py-4">
        <Link to="/" className="flex items-center gap-2.5 text-white tracking-wide group">
          <span className="inline-flex h-9 w-9 items-center justify-center rounded-xl bg-blue-600 text-white shadow-sm shadow-blue-600/30 group-hover:bg-blue-500 transition">
            <Rocket size={18} strokeWidth={2.25} aria-hidden="true" />
          </span>
          <span className="text-lg font-semibold">UPSTART</span>
        </Link>

        <ul className="hidden md:flex gap-8 text-white text-sm font-medium">
          <li className="hover:text-gray-300 transition">
            <Link to="/">Home</Link>
          </li>
          <li className="hover:text-gray-300 transition">
            <Link to="/marketplace">Marketplace</Link>
          </li>
          <li className="hover:text-gray-300 transition">
            <Link to="/mentors">Find Mentors</Link>
          </li>
          <li className="hover:text-gray-300 transition">
            <Link to="/about">About</Link>
          </li>
          <li className="hover:text-gray-300 transition">
            <Link to="/contact">Contact Us</Link>
          </li>
        </ul>

        <div className="hidden md:flex items-center gap-3">
          <AuthNavLink
            to="/login"
            className="bg-blue-900 border border-blue-800 hover:bg-blue-800 text-white text-sm font-medium px-5 py-2 rounded-md transition"
          >
            Login
          </AuthNavLink>
          <AuthNavLink
            to="/signup"
            className="bg-blue-600 hover:bg-blue-500 text-white text-sm font-medium px-5 py-2 rounded-md transition shadow-sm"
          >
            Sign Up
          </AuthNavLink>
        </div>

        <button
          type="button"
          className="md:hidden text-white focus:outline-none p-1.5 rounded-lg hover:bg-white/10 transition"
          onClick={() => setIsOpen(!isOpen)}
          aria-label={isOpen ? "Close menu" : "Open menu"}
        >
          {isOpen ? <X size={22} strokeWidth={2} /> : <Menu size={22} strokeWidth={2} />}
        </button>
      </nav>

      {isOpen && (
        <div className="md:hidden bg-blue-950 border-t border-blue-900 px-6 py-6 space-y-4 text-white text-sm font-medium">
          <Link to="/" onClick={() => setIsOpen(false)} className="block text-center hover:text-gray-300">Home</Link>
          <Link to="/marketplace" onClick={() => setIsOpen(false)} className="block text-center hover:text-gray-300">Marketplace</Link>
          <Link to="/mentors" onClick={() => setIsOpen(false)} className="block text-center hover:text-gray-300">Find Mentors</Link>
          <Link to="/about" onClick={() => setIsOpen(false)} className="block text-center hover:text-gray-300">About</Link>
          <Link to="/contact" onClick={() => setIsOpen(false)} className="block text-center hover:text-gray-300">Contact Us</Link>
          <hr className="border-blue-900 my-4" />
          <div className="flex flex-col gap-3">
            <AuthNavLink
              to="/login"
              onClick={() => setIsOpen(false)}
              className="block w-full text-center bg-blue-600 py-2.5 rounded-md hover:bg-blue-500 transition"
            >
              Login
            </AuthNavLink>
            <AuthNavLink
              to="/signup"
              onClick={() => setIsOpen(false)}
              className="block w-full text-center bg-blue-600 py-2.5 rounded-md hover:bg-blue-500 transition"
            >
              Sign Up
            </AuthNavLink>
          </div>
        </div>
      )}
    </header>
  );
}

export default Header;
