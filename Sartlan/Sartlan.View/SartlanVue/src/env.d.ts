// Ambient declarations for the app's own globals.
// The Electron-era Window augmentation that used to live here (ipcRenderer,
// filesProvider, a better-sqlite3 Database) described an back end that no longer
// exists; the SPA talks to the ASP.NET API over HTTP now.

// The commit this page was built from, injected by Vite (vite.config.ts). The left menu shows it so
// the running service can be compared against the repository.
export {
};

declare global {
  const __APP_VERSION__: string;
}
