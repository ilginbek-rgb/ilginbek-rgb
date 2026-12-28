/** A GLB bundled into the script as bytes (esbuild `binary` loader). */
declare module '*.glb' {
  const bytes: Uint8Array;
  export default bytes;
}

/** An image bundled into the script as bytes (esbuild `binary` loader). */
declare module '*.jpg' {
  const bytes: Uint8Array;
  export default bytes;
}

declare module '*.png' {
  const bytes: Uint8Array;
  export default bytes;
}

/** Raw numbers bundled into the script as bytes (esbuild `binary` loader). */
declare module '*.bin' {
  const bytes: Uint8Array;
  export default bytes;
}
