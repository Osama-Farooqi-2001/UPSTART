import React from "react";
import { Link } from "react-router-dom";
import { MapPin, Phone, Mail, Heart, Rocket } from "lucide-react";
import AuthNavLink from "../../src/components/AuthNavLink";

function Footer() {
  return (
    <footer className="w-full bg-blue-950 py-12 px-6 sm:px-12 md:px-20 text-white">
      <div className="max-w-7xl mx-auto grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-8 mb-10">
        <div className="flex flex-col gap-4">
          <div className="flex items-center gap-2.5">
            <span className="inline-flex h-9 w-9 items-center justify-center rounded-xl bg-blue-600 text-white">
              <Rocket size={18} strokeWidth={2.25} aria-hidden="true" />
            </span>
            <h2 className="text-xl font-semibold tracking-wide">Upstart</h2>
          </div>
          <div className="flex flex-col gap-2.5 text-sm text-gray-300">
            <p className="inline-flex items-center gap-2">
              <MapPin size={15} className="text-blue-400 shrink-0" aria-hidden="true" />
              Karachi
            </p>
            <p className="inline-flex items-center gap-2">
              <Phone size={15} className="text-blue-400 shrink-0" aria-hidden="true" />
              0342-2244545
            </p>
            <p className="inline-flex items-center gap-2">
              <Mail size={15} className="text-blue-400 shrink-0" aria-hidden="true" />
              info@upstart.com
            </p>
          </div>
        </div>

        <div>
          <h3 className="font-bold text-base mb-4">Explore</h3>
          <ul className="flex flex-col gap-2 text-sm text-gray-300">
            <li><Link to="/marketplace" className="hover:text-white transition">Marketplace</Link></li>
            <li><Link to="/mentors" className="hover:text-white transition">Book Mentors</Link></li>
            <li><AuthNavLink to="/signup" className="hover:text-white transition">Join as Vendor</AuthNavLink></li>
          </ul>
        </div>

        <div>
          <h3 className="font-bold text-base mb-4">Support</h3>
          <ul className="flex flex-col gap-2 text-sm text-gray-300">
            <li><Link to="/contact" className="hover:text-white transition">Contact & Help</Link></li>
          </ul>
        </div>

        <div>
          <h3 className="font-bold text-base mb-4">Account</h3>
          <ul className="flex flex-col gap-2 text-sm text-gray-300">
            <li><AuthNavLink to="/login" className="hover:text-white transition">Sign In</AuthNavLink></li>
            <li><AuthNavLink to="/signup" className="hover:text-white transition">Register</AuthNavLink></li>
          </ul>
        </div>
      </div>

      <hr className="border-t border-gray-700 max-w-7xl mx-auto my-6" />

      <div className="max-w-7xl mx-auto flex flex-col sm:flex-row justify-between items-center text-sm text-gray-400 gap-4">
        <p>© {new Date().getFullYear()} Upstart. All rights reserved.</p>
        <p className="inline-flex items-center gap-1.5">
          Built with
          <Heart size={14} className="text-rose-400 fill-rose-400/30" aria-hidden="true" />
          for entrepreneurs
        </p>
      </div>
    </footer>
  );
}

export default Footer;
