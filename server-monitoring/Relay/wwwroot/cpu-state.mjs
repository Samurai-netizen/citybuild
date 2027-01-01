// Derives presentation state and chart segments from a CPU series.

/// Returns the latest measured value, data status and continuous segments within the last hour.
export function cpuState({ samples, sampleSeconds }, now, disconnected = false) {
    const segments = [];
    let segment = [];
    let latest;
    for (const sample of samples) {
        const timestamp = Date.parse(sample.at);
        if (timestamp <= now - 3_600_000) {
            continue;
        }

        if (sample.busyPercent === null || (latest && timestamp - Date.parse(latest.at) > sampleSeconds * 2000)) {
            segment = [];
        }

        if (sample.busyPercent !== null) {
            if (segment.length === 0) {
                segments.push(segment);
            }

            segment.push(sample);
            latest = sample;
        }
    }

    const tail = samples.at(-1);
    let status = "Waiting for sample";
    if (disconnected || (tail && now - Date.parse(tail.at) > sampleSeconds * 2000)) {
        status = "Stale";
    } else if (tail?.busyPercent === null) {
        status = "Unavailable";
    } else if (latest) {
        status = "Live";
    }

    return { status, latest, segments };
}
