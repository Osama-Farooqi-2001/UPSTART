import React, { useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import {
  fetchMyWeeklyAvailability,
  saveMyWeeklyAvailability,
} from "../../../src/api/bookingsApi";

const WEEKDAYS = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

export default function MentorAvailabilityView() {
  const [days, setDays] = useState(
    WEEKDAYS.map((name, weekday) => ({
      weekday,
      weekdayName: name,
      enabled: false,
      times: [],
    }))
  );
  const [defaultTimes, setDefaultTimes] = useState([
    "10:00",
    "10:45",
    "11:30",
    "12:15",
    "13:00",
    "13:45",
  ]);
  const [upcoming, setUpcoming] = useState([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  useEffect(() => {
    setLoading(true);
    fetchMyWeeklyAvailability()
      .then((data) => {
        if (Array.isArray(data?.defaultSlotTimes) && data.defaultSlotTimes.length) {
          setDefaultTimes(data.defaultSlotTimes);
        }
        if (Array.isArray(data?.days) && data.days.length) {
          setDays(
            WEEKDAYS.map((name, weekday) => {
              const match = data.days.find((d) => Number(d.weekday) === weekday) || {};
              return {
                weekday,
                weekdayName: name,
                enabled: Boolean(match.enabled),
                times: Array.isArray(match.times) ? match.times : [],
              };
            })
          );
        }
        setUpcoming(Array.isArray(data?.upcomingOpenSlots) ? data.upcomingOpenSlots : []);
      })
      .catch((err) => setError(err?.response?.data?.message || err?.message || "Load failed."))
      .finally(() => setLoading(false));
  }, []);

  function toggleDay(weekday) {
    setDays((prev) =>
      prev.map((d) =>
        d.weekday === weekday
          ? {
              ...d,
              enabled: !d.enabled,
              times: !d.enabled && d.times.length === 0 ? [...defaultTimes] : d.times,
            }
          : d
      )
    );
  }

  function toggleTime(weekday, time) {
    setDays((prev) =>
      prev.map((d) => {
        if (d.weekday !== weekday) return d;
        const has = d.times.includes(time);
        return {
          ...d,
          times: has ? d.times.filter((t) => t !== time) : [...d.times, time].sort(),
          enabled: true,
        };
      })
    );
  }

  async function handleSave() {
    setSaving(true);
    setError("");
    setSuccess("");
    try {
      const saved = await saveMyWeeklyAvailability(days);
      setUpcoming(Array.isArray(saved?.upcomingOpenSlots) ? saved.upcomingOpenSlots : []);
      setSuccess("Availability saved. Upcoming open slots refreshed.");
    } catch (err) {
      setError(err?.response?.data?.message || err?.message || "Save failed.");
    } finally {
      setSaving(false);
    }
  }

  return (
    <div>
      <PageHeader
        title="Session availability"
        icon="🗓️"
        subtitle="Choose weekdays and 45-minute PKT slots entrepreneurs can book."
      />
      {error && (
        <div className="mb-4 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
        </div>
      )}
      {success && (
        <div className="mb-4 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-700">
          {success}
        </div>
      )}
      {loading ? (
        <p className="text-slate-500 text-sm">Loading…</p>
      ) : (
        <div className="space-y-4">
          {days.map((day) => (
            <div key={day.weekday} className="bg-white rounded-2xl border border-slate-200 p-4">
              <label className="flex items-center gap-3 font-semibold text-slate-900">
                <input
                  type="checkbox"
                  checked={day.enabled}
                  onChange={() => toggleDay(day.weekday)}
                  className="rounded border-slate-300"
                />
                {day.weekdayName}
              </label>
              {day.enabled && (
                <div className="mt-3 flex flex-wrap gap-2">
                  {defaultTimes.map((time) => {
                    const active = day.times.includes(time);
                    return (
                      <button
                        key={time}
                        type="button"
                        onClick={() => toggleTime(day.weekday, time)}
                        className={`px-3 py-1.5 rounded-full text-sm border ${
                          active
                            ? "bg-indigo-600 text-white border-indigo-600"
                            : "bg-white text-slate-700 border-slate-200 hover:border-indigo-300"
                        }`}
                      >
                        {time}
                      </button>
                    );
                  })}
                </div>
              )}
            </div>
          ))}
          <button
            type="button"
            onClick={handleSave}
            disabled={saving}
            className="rounded-xl bg-indigo-600 text-white font-semibold px-5 py-2.5 hover:bg-indigo-500 disabled:opacity-60"
          >
            {saving ? "Saving…" : "Save availability"}
          </button>

          <div className="bg-white rounded-2xl border border-slate-200 p-4">
            <h3 className="font-semibold text-slate-900 mb-2">Next open slots (preview)</h3>
            {upcoming.length === 0 ? (
              <p className="text-sm text-slate-500">
                No custom templates yet — default weekday slots (10:00–13:45 PKT) apply until you
                save.
              </p>
            ) : (
              <ul className="text-sm text-slate-700 space-y-1">
                {upcoming.slice(0, 12).map((s) => (
                  <li key={`${s.pktDate}-${s.pktStart}`}>{s.label}</li>
                ))}
              </ul>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
