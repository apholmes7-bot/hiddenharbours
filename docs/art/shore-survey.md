# Shoreline camera survey

The baseline is aa0ae4c8 with the PlayMode camera probe. All stations were checked at -1.55, 0 and +1.65 m at noon and 19:00, clear weather. These are fixed views. Where water leaves the frame entirely the bare bed is the subject.

| Station | Centre in metres | Height | Baseline observations |
| --- | --- | --- | --- |
| West flats close-up | -61.5, -3 and -62.4, -2 | 8 and 10 | The same curled and straight streaks persist at +1.16 m by day and -1.55 m at evening. Only removing weedline clears them. |
| West Gap beach | 16, -76 | 12 | Ochre drag across the high strand, most visible at low and mean water. Weak wet colour. White surf breaks abruptly by the brook at mean water. |
| West flats | -62, 15 | 10 | Comb marks through the tufts, repeated weed clumps, sharply striped ripple mud at low tide. Thin wet edge at mean water. |
| Bar | -96, 4 | 13 | Long level shelf at mean water. The pools persist at low water and a straight shallow band remains underwater at high tide. |
| North cove | 52, 69 | 12 | Heavy streaks curl around both sides of the brook. Regular ripple texture and an abrupt step at the brook mouth. |
| East cove | 96, 66 | 12 | Mostly exposed at mean tide. Marsh plants stand in high water. Their reflections form long vertical marks. |
| Wharf rocks | 192, -8 | 10 | Thin pale rim, little wet contrast on steep red rock and additional fine parallel strokes on the shelf. |
| Cliff foot | 157, -53 | 11 | Comb on the sand, abrupt dark weed wedge at low water and vertical reflections at high water. The wall itself has a wet foot. |
| Nine Mile Creek lagoon | -63, 120 | 11 | Strong horizontal ripple rows at low tide, angular edge and weak wet darkening. |
| Creek bank | -73, 177 | 12 | Long straight diagonal with a notch in the high foam. Tuft texture reaches high water. |
| Marsh pond | -53, 65 | 10 | Stiff reed spacing, little damp colour on the narrow bank. Reeds and their reflections remain in the flooded pool. |

The last three stations use NineMileCreek. The others use StPeters. Marsh plants are intertidal by design. Dune marram in the terrain texture needs a dry root. Water, reflection, pool geometry and elevations are separate from the terrain strips.

To repeat with the PlayMode ShoreSurvey tests, point HH_SHORE_SURVEY at a local output folder. The adjacent file with .txt appended holds one space-separated row per image in the order scene, filename stem, hour, water level, centre X and Y, view height, width and height in pixels. Use 384 by 240 for the table, 352 by 448 for the close-ups. Append probe for the independent wrack and weedline controls or time for 120 wall-clock frame intervals after 24 warm frames. Use an isolated test save and a graphics device.
