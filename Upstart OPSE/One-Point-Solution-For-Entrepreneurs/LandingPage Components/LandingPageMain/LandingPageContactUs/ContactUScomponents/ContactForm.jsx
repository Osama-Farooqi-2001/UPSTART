import React, { useState } from 'react';
import { createInquiry } from '../../../../src/api/inquiriesApi';

const CATEGORIES = [
  { value: 'General', label: 'General' },
  { value: 'BulkOrder', label: 'Bulk order' },
  { value: 'Pricing', label: 'Pricing' },
  { value: 'Partnership', label: 'Partnership' },
];

export default function ContactForm() {
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [category, setCategory] = useState('General');
  const [subject, setSubject] = useState('');
  const [message, setMessage] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [success, setSuccess] = useState('');
  const [error, setError] = useState('');

  async function handleSubmit(e) {
    e.preventDefault();
    setSuccess('');
    setError('');
    setSubmitting(true);
    try {
      await createInquiry({
        fullName: fullName.trim(),
        email: email.trim(),
        category,
        subject: subject.trim() || `${category} inquiry from ${fullName.trim() || 'guest'}`,
        message: message.trim(),
      });
      setSuccess('Inquiry sent. Our team will get back to you soon.');
      setFullName('');
      setEmail('');
      setCategory('General');
      setSubject('');
      setMessage('');
    } catch (err) {
      const apiMessage =
        err?.response?.data?.message ||
        err?.message ||
        'Could not send your inquiry. Please try again.';
      setError(apiMessage);
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="w-full lg:w-2/3 bg-slate-50 p-8 rounded-2xl border border-slate-200 shadow-sm">
      <h2 className="text-2xl font-bold text-blue-950 mb-6">Send a Message</h2>
      {success && (
        <div className="mb-4 rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">
          {success}
        </div>
      )}
      {error && (
        <div className="mb-4 rounded-lg border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-800">
          {error}
        </div>
      )}
      <form className="space-y-6" onSubmit={handleSubmit}>
        <div className="grid md:grid-cols-2 gap-6">
          <div className="flex flex-col gap-2">
            <label className="text-sm font-semibold text-blue-900">Full Name</label>
            <input
              type="text"
              value={fullName}
              onChange={(e) => setFullName(e.target.value)}
              required
              className="p-3 rounded-lg border border-slate-300 focus:ring-2 focus:ring-blue-400 outline-none"
              placeholder="Enter your name"
            />
          </div>
          <div className="flex flex-col gap-2">
            <label className="text-sm font-semibold text-blue-900">Email Address</label>
            <input
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
              className="p-3 rounded-lg border border-slate-300 focus:ring-2 focus:ring-blue-400 outline-none"
              placeholder="name@example.com"
            />
          </div>
        </div>
        <div className="grid md:grid-cols-2 gap-6">
          <div className="flex flex-col gap-2">
            <label className="text-sm font-semibold text-blue-900">Category</label>
            <select
              value={category}
              onChange={(e) => setCategory(e.target.value)}
              className="p-3 rounded-lg border border-slate-300 focus:ring-2 focus:ring-blue-400 outline-none bg-white"
            >
              {CATEGORIES.map((c) => (
                <option key={c.value} value={c.value}>
                  {c.label}
                </option>
              ))}
            </select>
          </div>
          <div className="flex flex-col gap-2">
            <label className="text-sm font-semibold text-blue-900">Subject</label>
            <input
              type="text"
              value={subject}
              onChange={(e) => setSubject(e.target.value)}
              className="p-3 rounded-lg border border-slate-300 focus:ring-2 focus:ring-blue-400 outline-none"
              placeholder="Optional subject"
            />
          </div>
        </div>
        <div className="flex flex-col gap-2">
          <label className="text-sm font-semibold text-blue-900">Message</label>
          <textarea
            value={message}
            onChange={(e) => setMessage(e.target.value)}
            required
            minLength={5}
            className="p-3 rounded-lg border border-slate-300 h-32 outline-none resize-none"
            placeholder="How can we help?"
          />
        </div>
        <button
          type="submit"
          disabled={submitting}
          className="w-full bg-blue-950 text-white font-bold py-4 rounded-lg hover:bg-blue-900 transition-all shadow-md active:scale-95 disabled:opacity-60"
        >
          {submitting ? 'Sending…' : 'Send Message'}
        </button>
      </form>
    </div>
  );
}
