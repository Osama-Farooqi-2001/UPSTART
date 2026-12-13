import React from "react";
import Hero from "./components/Hero";
import Features from "./components/Features";
import ServicesGrid from "./components/ServicesGrid";
import HomeCarouselsSection from "./components/HomeCarouselsSection";
import LiveCounter from "./components/LiveCounter";
import Testimonials from "./components/Testimonials";

const MainBackground = () => {
  return (
    <div className="flex flex-col w-full bg-gray-50">
      <Hero />
      <Features />
      <ServicesGrid />
      <HomeCarouselsSection />
      <LiveCounter />
      <Testimonials items={demoReviews} />
    </div>
  );
};

export default MainBackground;

const demoReviews = [
  { 
    quote: "Finding verified packaging manufacturers on Upstart saved our clothing brand weeks of manual searching in local markets.", 
    author: "Zainab Malik", 
    role: "E-commerce Founder" 
  },
  { 
    quote: "Connecting with retail veterans gave us a clear logistics strategy that spreadsheets just couldn't solve.", 
    author: "Bilal Siddiqui", 
    role: "Operations Lead" 
  },
  { 
    quote: "Sourcing raw materials and tracking delivery statuses now happens on a single dashboard screen.", 
    author: "Hamza Shah", 
    role: "D2C Brand Owner" 
  },
  { 
    quote: "The vendor structure lets us manage bulk inventories and incoming warehouse shipments flawlessly.", 
    author: "Aisha Ahmed", 
    role: "Logistics Supplier" 
  },
  {
    quote: "Securing guidance from industry mentors helped us refine our B2B commercial launch pipeline smoothly.",
    author: "Mustafa Khan",
    role: "Tech Startup Trainee"
  }
];