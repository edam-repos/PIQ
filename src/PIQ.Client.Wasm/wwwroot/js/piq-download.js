// WAVE-3.40 (WI-0220, DEC-164): the viewer downloads an artifact the platform already served as bytes. The payload arrives as base64
// and is saved through a temporary anchor, so the browser keeps its own download semantics. Loaded as a plain script because the page
// invokes it by name (window.piqDownload.save).
window.piqDownload = {
    save(fileName, base64, contentType) {
        const binary = atob(base64);
        const bytes = new Uint8Array(binary.length);

        for (let index = 0; index < binary.length; index++) {
            bytes[index] = binary.charCodeAt(index);
        }

        const blob = new Blob([bytes], { type: contentType || 'application/octet-stream' });
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');

        anchor.href = url;
        anchor.download = fileName || 'artifact';
        document.body.appendChild(anchor);
        anchor.click();
        anchor.remove();
        URL.revokeObjectURL(url);
    },
};
