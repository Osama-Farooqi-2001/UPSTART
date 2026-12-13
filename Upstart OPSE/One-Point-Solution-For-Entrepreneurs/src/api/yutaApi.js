import API from "./api";

const MAX_MESSAGE_CHARS = 1000;
const MAX_HISTORY_TURNS = 6;
const MAX_TURN_CHARS = 500;

/**
 * Sends a chat turn to Yuta.
 * Role is resolved on the server from the JWT — do not send roleContext for auth.
 * `history` is the recent conversation ({ role: "user" | "assistant", content }), oldest first.
 */
export async function sendYutaMessage({ message, history = [] }) {
  const turns = history
    .filter((t) => (t.role === "user" || t.role === "assistant") && String(t.content ?? "").trim())
    .slice(-MAX_HISTORY_TURNS)
    .map((t) => ({ role: t.role, content: String(t.content).slice(0, MAX_TURN_CHARS) }));

  const response = await API.post(
    "/ai/yuta",
    {
      message: String(message ?? "").slice(0, MAX_MESSAGE_CHARS),
      history: turns,
    },
    { timeout: 90000 }
  );
  return response.data ?? {};
}
