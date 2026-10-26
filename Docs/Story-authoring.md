# Aurora story authoring

This is a developer and testing guide. The app does not load this file.

## Edit stories on a phone

Open **Edit stories**, then expand a story. You can change its title, latitude,
longitude, arrival radius, audio and order. **Use current location** copies the
latest GPS coordinates into that story's fields. **Save stories** saves on the
current device and immediately rebuilds the pins on both maps. **Save and show on
map** also centres both maps on the chosen stop, suspending GPS following until
recentring. Closing without saving discards the draft.

Device edits live in `story-local.json` under `Application.persistentDataPath`.
They survive restarts and override bundled or published content. They do not sync
back to Unity or to other phones. **Reload bundled stories** discards this local
override. The Unity editor has its own persistent data directory.

## Bundled and published content

`Assets/Resources/story.json` is the bundled source. **Aurora > Story Authoring**
provides the Unity authoring window and export tools. A phone needs a new build to
receive changed bundled content or code. An optional HTTPS catalog URL on
MapControl is checked every 60 seconds. Local edits take precedence over updates.

Keep stop IDs and the route ID stable: completion is saved against those IDs.
MapControl's audio-label list maps the catalog's local audio labels to AudioClips.
Remote audio URLs take precedence over local labels. Remote audio is not cached
persistently; bundled audio works offline.

## Arrival and the wolf

Arrival depends on the user's fresh GPS fix, the stop radius, and the dwell time
(default two seconds). The wolf does not have to arrive first. Completed stops do
not replay automatically. Ordered routes only activate the first unfinished stop.
AR needs tracking and detected ground before the wolf is placed and narration
starts. **Try again** retries a failed encounter; **Test XR** bypasses proximity.
Successful playback returns to the map without a completion announcement.

The map wolf is a visual guide along a straight line, not a pedestrian route.
`howling_wolf.png` marks its actual position on the overview. The first-person
trail uses `Wolf_Paw_Print.png`: at most 40 geographic prints, expiring after one
minute. The overview and map overlays hide during XR.

## Maps and buildings

Pan with one finger; pinch to zoom and twist two fingers to rotate. On desktop,
use left drag to pan, right drag to rotate, and the scroll wheel to zoom.
Recenter returns to the user's current position and resumes GPS following.

3D buildings are disabled for now because live Overpass downloads were unreliable.
The Infinity Code components remain in the project for future use, but neither
map starts building requests. The overview shows the boy icon at your GPS
position and the howling wolf at the guide's position. The first-person map uses
the peg person with a red base ring. The pawn keeps a minimum readable screen size as the map zooms. Its smaller
top direction arrow uses the device compass to point to the next
unfinished story and hides within five metres, in XR, and while editing.

## Verification

Use **Aurora > Start Map Checks** for the project Play Mode checks and **Run
Content Checks** for catalog validation. Test multi-touch, GPS accuracy, plane
detection and audio on a physical device before shipping. No geospatial AR
anchor is used; the AR wolf is placed on detected ground nearby.
