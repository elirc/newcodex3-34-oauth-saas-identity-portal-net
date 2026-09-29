const sessions = [
  { device: "Chrome on Windows", ip: "127.0.0.1", status: "Current" },
  { device: "Safari on iPhone", ip: "10.0.0.22", status: "Revoked" }
];
export default function App() {
  return <main><header><h1>Identity Portal</h1><p>Sessions, refresh tokens, revocation, and security events.</p></header><section>{sessions.map(session => <article key={session.device}><div><strong>{session.device}</strong><span>{session.ip}</span></div><em>{session.status}</em></article>)}</section></main>;
}
