'use strict';
/* the one table of step 1: edge, stretch, what pass 1 had, what stands today, what pass 2 does. Metres; measured 2027-01-02 on main. node checks/seams.cjs measures it again */
module.exports = [
  { edge: 'north', stretch: 'x -950 .. 330', what: 'height', pass_1: 'set first, the city to follow', today: 'the city’s last row, at most 0.0004 m from pass 1', change: 'none at the edge; now read from the city’s own sheet' },
  { edge: 'north', stretch: 'x -504.5 and 59.5', what: 'shoreline', pass_1: '-504.2 and 59.5', today: '-504.5 and 59.5', change: 'the new shores start at the city’s points' },
  { edge: 'north', stretch: 'x -950 .. 330', what: 'ground', pass_1: 'talus, shingle, shelf, weed; ripple and sand in the east', today: 'grass and lawn, foreshore, mud, silt, mud, foreshore, grass', change: 'the city’s kinds come over the edge in tongues up to 20 m deep' },
  { edge: 'north', stretch: 'x 207.75', what: 'road', pass_1: 'x 207.4, 18 degrees west of south, no shoulder', today: 'x 207.75, 20.56 degrees, 5.6 m wide and 0.5 m of shoulder each side', change: 'the road moved and turned to meet it' },
  { edge: 'north', stretch: 'x -448 .. 46, y 236', what: 'marks', pass_1: 'two pairs of city marks', today: '20 north cardinal buoys across the mouth, closing it', change: 'none here: the game side takes them out when this region opens' },
  { edge: 'north', stretch: 'x 42 .. 56, y 219 .. 224', what: 'height, on the city’s side', pass_1: '-', today: 'the bed drops 1.3 m within 5 m north of the edge', change: 'none here: written down for the city' },
  { edge: 'south', stretch: 'x -950 .. -190', what: 'height', pass_1: '-4.00', today: '-4.00; the new St Peters shoreline changes nothing at the edge', change: 'none' },
  { edge: 'south', stretch: 'x -950 .. -190', what: 'ground', pass_1: 'silt', today: 'shelf', change: 'St Peters’ shelf comes over the edge in tongues' },
  { edge: 'west', stretch: 'y 1 .. 219', what: 'height', pass_1: 'Cumberland within 0.01', today: 'the same', change: 'none at the edge' },
  { edge: 'west', stretch: 'y 1 .. 219', what: 'ground', pass_1: 'pass 1’s own bands', today: 'silt to y 132, ripple, sand from 155.5, marram from 167, grass from 170.5', change: 'Cumberland’s kinds come over the edge' },
  { edge: 'west', stretch: 'y -219 .. 1', what: 'height', pass_1: '-6, corner eased from -4 over 10 m', today: '-6', change: 'none' },
  { edge: 'south', stretch: 'x -190 .. 570', what: 'frame', pass_1: 'East Water slides 40 m south', today: 'East Water at (1520, -160), 760 x 520, 40 m over this region', change: 'East Water keeps its place and gives up its northern 40 m (see east_water); the slide stays as the other way' }];
