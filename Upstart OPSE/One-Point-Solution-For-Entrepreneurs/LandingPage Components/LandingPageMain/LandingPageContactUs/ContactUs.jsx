// // import ConstactForm from './ContactUScomponents/ContactForm';
// // import ContactHero from './ContactUScomponents/ContactHero';
// // import ContactInfo from './ContactUScomponents/ContactInfo';

// // const ContactUs = () => {
// //   return (
// //     <div className="flex flex-col w-full min-h-screen bg-white">
// //       <ContactHero />
// //       <section className="py-16 px-6 lg:px-24">
// //         <div className="max-w-6xl mx-auto flex flex-col lg:flex-row gap-12">
// //           <ContactForm />
// //           <ContactInfo />
// //         </div>
// //       </section>
// //     </div>
// //   );
// // };

// // export default ContactUs;

// import React from "react";

// const ContactUs = () => {
//   return (
//     <div className="flex flex-col w-full min-h-screen bg-white">
//       {/* 1. HERO SECTION */}
//       <section className="bg-blue-950 text-white py-20 px-6 text-center">
//         <div className="max-w-3xl mx-auto space-y-4">
//           <h1 className="text-4xl md:text-5xl font-bold">Contact Our Team</h1>
//           <p className="text-lg text-slate-300">
//             Have a question about the Upstart ecosystem? We are here to help you navigate our services.
//           </p>
//         </div>
//       </section>

//       {/* 2. MAIN CONTENT AREA */}
//       <section className="py-16 px-6 lg:px-24">
//         <div className="max-w-6xl mx-auto flex flex-col lg:flex-row gap-12">
          
//           {/* LEFT COLUMN: The Form */}
//           <div className="lg:w-2/3 bg-slate-50 p-8 rounded-2xl border border-slate-200 shadow-sm">
//             <h2 className="text-2xl font-bold text-blue-950 mb-6">Send a Message</h2>
//             <form className="space-y-6" onSubmit={(e) => e.preventDefault()}>
//               <div className="grid md:grid-cols-2 gap-6">
//                 <div className="flex flex-col gap-2">
//                   <label className="text-sm font-semibold text-blue-900">Full Name</label>
//                   <input 
//                     type="text" 
//                     className="p-3 rounded-lg border border-slate-300 focus:ring-2 focus:ring-blue-400 outline-none transition" 
//                     placeholder="Enter your name" 
//                   />
//                 </div>
//                 <div className="flex flex-col gap-2">
//                   <label className="text-sm font-semibold text-blue-900">Email Address</label>
//                   <input 
//                     type="email" 
//                     className="p-3 rounded-lg border border-slate-300 focus:ring-2 focus:ring-blue-400 outline-none transition" 
//                     placeholder="name@example.com" 
//                   />
//                 </div>
//               </div>

//               <div className="flex flex-col gap-2">
//                 <label className="text-sm font-semibold text-blue-900">Inquiry Type</label>
//                 <select className="p-3 rounded-lg border border-slate-300 outline-none bg-white">
//                   <option>General Inquiry</option>
//                   <option>Partnership Opportunities</option>
//                   <option>Technical Support</option>
//                   <option>Billing Question</option>
//                 </select>
//               </div>

//               <div className="flex flex-col gap-2">
//                 <label className="text-sm font-semibold text-blue-900">Message</label>
//                 <textarea 
//                   className="p-3 rounded-lg border border-slate-300 h-32 outline-none transition resize-none" 
//                   placeholder="How can we help?"
//                 ></textarea>
//               </div>

//               <button className="w-full bg-blue-950 text-white font-bold py-4 rounded-lg hover:bg-blue-900 transition-all shadow-md active:scale-[0.98]">
//                 Send Message
//               </button>
//             </form>
//           </div>

//           {/* RIGHT COLUMN: Contact Details & FAQ */}
//           <div className="lg:w-1/3 space-y-8">
//             <div>
//               <h3 className="text-xl font-bold text-blue-950 mb-4">Direct Support</h3>
//               <div className="space-y-4">
//                 <div className="flex items-start gap-4 p-4 bg-blue-50 rounded-xl border border-blue-100">
//                   <div className="text-blue-600 mt-1">📧</div>
//                   <div>
//                     <p className="font-bold text-blue-900">Email Us</p>
//                     <p className="text-sm text-slate-600">support@upstart.com</p>
//                   </div>
//                 </div>
//                 <div className="flex items-start gap-4 p-4 bg-blue-50 rounded-xl border border-blue-100">
//                   <div className="text-blue-600 mt-1">📍</div>
//                   <div>
//                     <p className="font-bold text-blue-900">Office</p>
//                     <p className="text-sm text-slate-600">123 Tech Avenue, Innovation City</p>
//                   </div>
//                 </div>
//               </div>
//             </div>

//             <div className="p-6 bg-slate-900 rounded-2xl text-white">
//               <h3 className="text-lg font-bold mb-2">Help Center</h3>
//               <p className="text-sm text-slate-400 mb-4">Check our documentation for instant answers to common questions.</p>
//               <button className="text-sm font-bold text-blue-400 hover:text-blue-300 transition">
//                 View FAQ →
//               </button>
//             </div>
//           </div>
//         </div>
//       </section>
//     </div>
//   );
// };

// export default ContactUs;

import React from "react";
import ContactHero from "./ContactUScomponents/ContactHero";
import ContactForm from './ContactUScomponents/ContactForm';
import ContactInfo from './ContactUScomponents/ContactInfo';

const ContactUs = () => {
  return (
    <div className="flex flex-col w-full min-h-screen bg-white">
      <ContactHero />
      
      {/* Container to handle the split layout alignment */}
      <section className="py-16 px-6 lg:px-24">
        <div className="max-w-6xl mx-auto flex flex-col lg:flex-row gap-12 items-start">
          <ContactForm />
          <ContactInfo />
        </div>
      </section>
    </div>
  );
};

export default ContactUs;