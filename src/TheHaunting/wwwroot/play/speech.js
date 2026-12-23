/** Uses the phone's own voices, so nothing is sent anywhere. The words are always on screen too, in case a phone has no voice. */
export const canSpeak = "speechSynthesis" in window;

/** Phones only let a page talk if it starts during a tap, and the caller's words arrive a moment after it. */
export function allowSpeech() {
  if (canSpeak) {
    speechSynthesis.cancel();
    speechSynthesis.speak(new SpeechSynthesisUtterance(" "));
  }
}

export function speakAs(text, { pitch, rate }) {
  if (!canSpeak) {
    return;
  }
  speechSynthesis.cancel();
  const words = new SpeechSynthesisUtterance(text);
  const english = speechSynthesis.getVoices().filter(v => v.lang.startsWith("en") && v.localService);
  words.voice = english.find(v => v.lang.replace("_", "-") === "en-GB") ?? english[0] ?? null;
  words.lang = words.voice?.lang ?? "en-GB";
  words.pitch = pitch;
  words.rate = rate;
  speechSynthesis.speak(words);
}

export function hush() {
  if (canSpeak) {
    speechSynthesis.cancel();
  }
}
