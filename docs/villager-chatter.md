## Village conversations on St Peters

DialoguePresenter tracks the speaker with a screen-space panel and tail, name chip and options. BubbleFace uses the baked HarbourType with DialogueBubbleKit art. DialogueTypewriterTick reaches TalkTickPlayer through the audio director. Overheard uses 35% by default with spacing and player priority. The existing ticks are 2D.

NpcConversationDirector already runs longer scripted exchanges through AmbientSpeechPresenter (three slots). FlatsTide targets flats_dig at 17.5-18.4 and GreenDory targets green_b at 19.75-20.4. These are windows, not guaranteed meetings. Give them priority.

Base schedules before jitter, travel and day variations
- Marguerite and Eileen sit 0.99 m apart at tavern_table_a/b from 20.47 until band time at 21.5.
- Store customers Junior, Angus and Rose gather by Marguerite at lunch. Marguerite shuts the board at 17.5. No second regular is scheduled at the counter then. Stage a customer for closing footage only.
- Junior digs near Eileen at the flats lookout late afternoon (3 m). At the wharf Rene, Theresa and Dougie work consecutive stage posts 4.7 m apart in the morning.
- Rose, Junior, Marguerite and Fernand gather on the green after 18.5. Paul and Monique occupy adjacent white gable steps at 19.5.

## Tuning and filming

`Assets/_Project/Resources/ChatterSettings.asset` controls the range and cadence. Density is the fraction of eligible windows that get an exchange. Set it to 0 to turn spontaneous chatter off or 1 for every eligible window. The director shares one world-space bubble across pairs. A 2.1 second opening, half-second beat, 2.1 second answer and ten seconds of rest make up the default window. Interruption cancels the rest of that exchange.

One ChatterDef under Resources/Chatter holds the two related lines. Each line uses one picture or up to three short words. The opening speaker must match the optional npc id, place and activity. Hours include the start and exclude the end. Quiet means glass or calm water, blowing means lively or higher. ChatterArt contains the point-filtered icon strip and the original dialogue panel and tail.

In an editor or development build, call `ChatterDirector.Instance.Pin(a, b, "chatter.band_tonight", startSeconds)` on a settled pair. Seek the clock to startSeconds + the desired offset, then allow three frames before the camera grab. Call `Unpin()` to return to spontaneous play. The pin overrides the draw and start time, and keeps the pose, distance, visibility and player-dialogue guards. Run ChatterPlatePlayTests with `-chatterPlates <output-directory>` and an isolated test save to film the evening table, store closing and daytime wharf. The closing shopper uses a temporary routine copy.
