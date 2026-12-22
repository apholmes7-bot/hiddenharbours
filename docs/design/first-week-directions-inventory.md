# St Peters directions before the first-week edit

Base 80fba4b5bfb8a0e96a5e533373d74d9d9cfd7e4a. Paths start at Assets/_Project. Indices start at zero. Yes means consistent with the island route, including non-directive local colour. It does not certify every transaction. The audit saw a carried bucket refused and a shovel-only clam accepted. A licence costs 15 from the opening 20. The rod and cod paper cost 60 each. Basil's slip sale costs 80. None of the four supplies costs coin.

|When|Who and how it is selected|True for this week?|
|---|---|---|
|Landing|World/OnboardingDirector.Update reads OnboardingProgress.StepFor. Talk to Ginny until met. Mailbox and repeat read use NedLetter. The old WorldStrings inheritance dialogue is a legacy fallback, not the island NPC asset.|Talk yes, letter route no.|
|Tools and dig|Ginny appends both fee lines while ginny_fronted_clam_fee is true, even after purchase. Junior describes the signs. The shovel is by the mailbox. Check Tab for the next low, E at the holes and E to stow.|Dig yes. A set duration, repayment errand and guaranteed bucket sale are unreliable.|
|First catch and sale|Any catch or later purchase advances the old hint. The shellfish sale fact is independent. Marguerite offers the gear and sell rows. Special orders have a delivery delay in Resources/SpecialOrders.|No. A kept catch is not a sale.|
|Rod and hull|Old hint checks cod then gear then purchase. Slip sale is available independently. The rod must be held to cast.|No mainland trip. The shop and slip are local.|
|Mending|SupplyRunTalk names the list on finishing Basil's talk. Ask gifts at home. Odile gives plank and nails, Rose oakum, Alban paint. Clue rungs advance on asking. Each job takes a hold, in order, at the slip.|No payment. A tap pauses. Completed job flags also satisfy gift receipt.|
|Launch and first fish|After paint tap launch. BoatRepaired starts a timed farewell. Then StoryGate reads mend, cod, fish from dory, sale, day in order. Take a rod aboard at the pier head and flick to cast.|No trip home. Keep a finfish aboard.|
|Days five and six|If all other facts hold only the day note remains. After the forecast Basil offers two pots once. The tavern band plays 21:30–23:00 per tavern_band.st_peters.|Wait is vague. Both are local.|
|Seven or later|WorldInteractor.BeginStoryGate adds the missing hint or daytime invitation after repeat speech. At 17:00–04:30 it substitutes the word. DemoAfterLine follows the word. Full game weather turns after sleep.|Supper yes. Old repeat invalidates it.|

The tables include conditional and empty-sale replies, chatter, optional errands, and non-directional lines next to instructions. Inner voice uses the subject or cue named by its file. Slip lines use the corresponding refusal or job outcome. Generic control prompts apply only while the action is offered. Outside-demo rows distinguish retained material from reachable directions.


## Talk / read

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Data/NPCs/Dialogue/AlbanDoucetFirst.asset|FirstLines[0]|You walked the whole neck? Not many do.|Yes|
|Data/NPCs/Dialogue/AlbanDoucetFirst.asset|FirstLines[1]|Alban Doucet. I keep the light.|Yes|
|Data/NPCs/Dialogue/AlbanDoucetFirst.asset|RepeatLines[0]|Two beams, twelve seconds round. She has not missed a night.|Yes|
|Data/NPCs/Dialogue/BasilFirst.asset|FirstLines[0]|Basil Samson. Forty-one years I went out that channel, and now I come down of a morning to watch the water do it without me.|Yes|
|Data/NPCs/Dialogue/BasilFirst.asset|FirstLines[1]|They'll tell you the sea is fair. She isn't. She's honest — that's a different animal. She'll feed you and drown you the same week and think nothing of either.|Yes|
|Data/NPCs/Dialogue/BasilFirst.asset|FirstLines[2]|So read her yourself. Don't take my word for it, and don't take the boat's. Yours.|Yes|
|Data/NPCs/Dialogue/BasilFirst.asset|RepeatLines[0]|Tide's doing what it said it would. That's the only promise you'll get out here.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|LightLines[0]|Barely a breath this morning, and what there is comes off the {from}.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|LightLines[1]|Light air out of the {from}. Hardly a cat's paw on her.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|LightLines[2]|Flat as a plate, near enough. A light air from the {from}.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|ModerateLines[0]|Nice little breeze out of the {from} this morning.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|ModerateLines[1]|Wind's {from}, a working breeze and no more.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|ModerateLines[2]|Steady breeze from the {from}, enough to put a ripple on her.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|FreshLines[0]|Fresh out of the {from} this morning, and a bit of a chop with it.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|FreshLines[1]|She's freshening from the {from}. You'll feel it on the oars.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|FreshLines[2]|Wind's {from} and fresh. White caps out past the point.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|TooMuchLines[0]|Blowing hard out of the {from}, white water all along the point.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|TooMuchLines[1]|Wind's {from}, and too much of it. Hear it in the wires?|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|TooMuchLines[2]|She's kicking up from the {from}. That's a lop no dory wants.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|GaleLines[0]|Blowing a gale from the {from}. I'd not stand on the end of the wharf, never mind row.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|GaleLines[1]|A whole gale out of the {from}. Even the gulls have given up.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|GaleLines[2]|Gale of wind from the {from}, and the sea's gone white.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|HoldingLines[0]|Holds like that all day, I'd say. Fair for the dory.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|HoldingLines[1]|Won't change much before dark. A good day to row.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|HoldingLines[2]|She'll keep like that. Take the dory out and enjoy it.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|BuildingLines[0]|Comes up a bit by afternoon, but nothing a dory can't take. Mind the row home.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|BuildingLines[1]|More of it later on. Still fit for rowing; keep your bow to it.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|BuildingLines[2]|Freshens after noon, but not past what a dory can stand.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|EasingLines[0]|Eases off by afternoon. Fair for the dory, and fairer later.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|EasingLines[1]|Dropping away later. A lovely row by the afternoon.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|EasingLines[2]|Lies down after noon. You'll have it easy coming home.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|HomeEarlyLines[0]|But it builds by afternoon, too much for a dory then. Row early and be home by noon.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|HomeEarlyLines[1]|Comes up hard later on. Go out early if you go, and don't be late back.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|HomeEarlyLines[2]|Won't last. By afternoon it's no day for a dory, so get your rowing done this morning.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|StayInLines[0]|No day for a dory. Stay in the harbour.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|StayInLines[1]|Leave the dory where she lies today. She'll keep, and so will you.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|StayInLines[2]|Not today. Mend your gear and let it blow.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|StayInEasingLines[0]|Eases off later, but not enough to trust. Stay in the harbour today.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|StayInEasingLines[1]|She'll lie down some by evening. Too late for the dory; leave it till tomorrow.|Yes|
|Data/NPCs/Dialogue/BasilWeatherRead.asset|StayInEasingLines[2]|Drops a bit after noon, but it's still no day for a dory.|Yes|
|Data/NPCs/Dialogue/EileenFirst.asset|FirstLines[0]|Eileen Doiron. I keep the school — one room, and lately not a great many in it.|Yes|
|Data/NPCs/Dialogue/EileenFirst.asset|FirstLines[1]|Eleven children when I started here. Four now. The rest went up the road, and the road doesn't send them back.|Yes|
|Data/NPCs/Dialogue/EileenFirst.asset|FirstLines[2]|So I teach mine what the road can't: the tide table, the compass, and how to keep their own accounts. You came the other way, which makes you rare. Don't waste it.|Yes|
|Data/NPCs/Dialogue/EileenFirst.asset|RepeatLines[0]|Still here. Still four of them. Read your tide before you cross that bar.|No / bar closed|
|Data/NPCs/Dialogue/FernandFirst.asset|FirstLines[0]|Fernand Comeau. Marguerite's husband. The back room is mine: the ice, the gas, and whatever the boat leaves on the step.|Yes|
|Data/NPCs/Dialogue/FernandFirst.asset|FirstLines[1]|When she walks the mail I mind the counter. I don't carry the prices in my head the way she does, so I write down what you took.|Yes|
|Data/NPCs/Dialogue/FernandFirst.asset|FirstLines[2]|Our girl is at the university in Antigonish. Eileen says the road doesn't send them back. I say it sends them home at Christmas.|Yes|
|Data/NPCs/Dialogue/FernandFirst.asset|RepeatLines[0]|Ice is in and the gas is topped up. Of an evening you'll find the two of us on the green, or at the door table in the tavern.|Yes|
|Data/NPCs/Dialogue/GinnyDemoWord.asset|FirstLines[0]|You've found your feet here, child.|Yes|
|Data/NPCs/Dialogue/GinnyDemoWord.asset|FirstLines[1]|There's plenty of fishing left on this shore. Come home for supper.|Yes|
|Data/NPCs/Dialogue/GinnyOpening.asset|FirstLines[0]|Oh, child — you made it out to the island. Your uncle Ned thought the world of you, you know.|Yes|
|Data/NPCs/Dialogue/GinnyOpening.asset|FirstLines[1]|He's gone to the deep now, rest him. He left you his cottage and his memory — but the old dory of his is past mending, and there's no boat handed to you here.|Yes|
|Data/NPCs/Dialogue/GinnyOpening.asset|FirstLines[2]|No matter. We earn our way on this coast. When the big tide drops, the flats out front bare — get the shovel and dig CLAMS where you see the two little squirts.|Partial / paper first|
|Data/NPCs/Dialogue/GinnyOpening.asset|FirstLines[3]|Then the sandbar to Nine Mile Creek opens up, dry enough to walk. Go before the flood seals it, mind — dawdle and you're stuck till the next low.|No / stale|
|Data/NPCs/Dialogue/GinnyOpening.asset|FirstLines[4]|In Nine Mile Creek, sell your clams, buy a COD LICENCE and a ROD, and save. There's a damaged dory for sale at the shipwright — buy her, pay to put her right, and she's truly yours.|No / stale|
|Data/NPCs/Dialogue/GinnyOpening.asset|FirstLines[5]|Then sail her home to Coddle Cove. That's where your harbour starts. Off you go, now — the tide won't wait on us.|No / stale|
|Data/NPCs/Dialogue/GinnyOpening.asset|RepeatLines[0]|Back already? Good. Watch the tide — clams on the flats at low water, then the bar to Nine Mile Creek.|No / stale|
|Data/NPCs/Dialogue/GinnyOpening.asset|RepeatLines[1]|Sell, licence, rod, then buy and mend that dory. Earn her, and she'll be yours for good.|No / stale|
|Data/NPCs/Dialogue/GinnyOpening.asset|ConditionalLines[0]|And your CLAM LICENCE — I've put the fee in your hand, so walk up to the store and sign for it yourself. It's your name that has to go on the paper, not mine.|No / stale|
|Data/NPCs/Dialogue/GinnyOpening.asset|ConditionalLines[1]|It's not a gift, mind. It goes in the book at the counter, and that book keeps better than I do. Square it with me when the flats start paying you.|No / stale|
|Data/NPCs/Dialogue/GinnyPendingMorning.asset|FirstLines[0]|Get some sleep, child. Mind the tide when you go.|Outside demo|
|Data/NPCs/Dialogue/GinnyWeatherWord.asset|FirstLines[0]|You've found your feet here, child.|Outside demo|
|Data/NPCs/Dialogue/GinnyWeatherWord.asset|FirstLines[1]|Try Nine Mile Creek come morning. Mind the tide.|Outside demo|
|Data/NPCs/Dialogue/GiseleFirst.asset|FirstLines[0]|Gisèle Poirier, from the farmhouse up the hill. You've met my Raymond, I'd say. Everybody meets Raymond.|Yes|
|Data/NPCs/Dialogue/GiseleFirst.asset|FirstLines[1]|Mornings I see Eileen off down the hill to her school. Then it's my rows in the west garden, beside Monique's.|Yes|
|Data/NPCs/Dialogue/GiseleFirst.asset|FirstLines[2]|Eileen boards with us, so the table is never quiet. And Junior comes up for his supper when he remembers.|Yes|
|Data/NPCs/Dialogue/GiseleFirst.asset|RepeatLines[0]|Fine evening. If the wind lets me, I'll be down on the green after supper.|Yes|
|Data/NPCs/Dialogue/HubertFirst.asset|FirstLines[0]|Come in out of it. You'll be the one up at Ginny's. Hubert Gaudet. I keep the place, and I live over it.|Yes|
|Data/NPCs/Dialogue/HubertFirst.asset|FirstLines[1]|Door's open at noon and I shut it at midnight. Before noon I'm out on the island like anybody else.|Yes|
|Data/NPCs/Dialogue/HubertFirst.asset|RepeatLines[0]|There he is. Sit where you like, the stools don't mind.|Yes|
|Data/NPCs/Dialogue/HubertFirst.asset|Options[0].Label|Have you kept the place long?|Yes|
|Data/NPCs/Dialogue/HubertFirst.asset|Options[0].ReplyLines[0]|Long enough that the stools are worn to the people who sit on them. My father had it before me.|Yes|
|Data/NPCs/Dialogue/HubertFirst.asset|Options[0].ReplyLines[1]|The flat upstairs came with it. I go up those stairs at half past twelve, and down them again with the sun.|Yes|
|Data/NPCs/Dialogue/JuniorFirst.asset|FirstLines[0]|Two squirts in the sand, that's a clam. One squirt's a worm, and you'll wreck your back learning the difference.|Yes|
|Data/NPCs/Dialogue/JuniorFirst.asset|FirstLines[1]|Junior Poirier. Everybody on this island wants an engine. I've made more this month bent over these flats than half the fellas who've got one to feed.|Yes|
|Data/NPCs/Dialogue/JuniorFirst.asset|FirstLines[2]|Four hours she's down, then she's the sea's again. Be off the bar before that.|No / variable tide|
|Data/NPCs/Dialogue/JuniorFirst.asset|RepeatLines[0]|Dig while she's down. That's the whole trick.|Yes|
|Data/NPCs/Dialogue/LucieFirst.asset|FirstLines[0]|I'm Lucie. I'm nine. Sam is seven, so I'm in charge.|Yes|
|Data/NPCs/Dialogue/LucieFirst.asset|FirstLines[1]|Miss Doiron lets me ring the bell. Sam isn't allowed since the time with the rope.|Yes|
|Data/NPCs/Dialogue/LucieFirst.asset|FirstLines[2]|Did you really come over the bar by yourself? Mama says nobody comes here on purpose.|No / bar closed|
|Data/NPCs/Dialogue/LucieFirst.asset|RepeatLines[0]|I'm still in charge.|Yes|
|Data/NPCs/Dialogue/MargueriteFirst.asset|FirstLines[0]|You'll be the one stopping up at Ginny's. Word gets round this island faster than the tide does.|Yes|
|Data/NPCs/Dialogue/MargueriteFirst.asset|FirstLines[1]|LeBlanc's, such as it is. Shovel, line, bait, and whatever the boat brings me. If I haven't got it, you don't need it yet.|No / stock or destination|
|Data/NPCs/Dialogue/MargueriteFirst.asset|FirstLines[2]|And I'll not price my neighbours the way they do over at Nine Mile Creek. A store that squeezes a small place kills it — and then where's the store?|No / stock or destination|
|Data/NPCs/Dialogue/MargueriteFirst.asset|RepeatLines[0]|Back again. If you're for the flats, go on the falling tide — I'll still be here after.|Yes|
|Data/NPCs/Dialogue/MargueriteFirst.asset|Options[0].Label|What have you got in?|Yes|
|Data/NPCs/Dialogue/MargueriteFirst.asset|Options[1].Label|Will you take what's in my bucket?|Partial / carried sale failed|
|Data/NPCs/Dialogue/MargueriteFirst.asset|Options[1].ReplyLines[0]|₲{payout} for the lot, and it's on the scale there where you can see it.|Yes|
|Data/NPCs/Dialogue/MargueriteFirst.asset|Options[1].ReplyLines[1]|I'll be straight with you — Wendell would give you more for that over at the creek, and he'd be right to. I sell to the same island I buy from, so I can't.|No / stock or destination|
|Data/NPCs/Dialogue/MargueriteFirst.asset|Options[1].ReplyLines[2]|But you're standing here and he isn't, and it's off your hands. Some days that is the whole of it.|Yes|
|Data/NPCs/Dialogue/MargueriteFirst.asset|Options[1].NothingToSellLines[0]|There's nothing in that bucket but air, my dear. Bring it back with something in it and I'll weigh it gladly.|Partial / carried sale failed|
|Data/NPCs/Dialogue/MargueriteFirst.asset|Options[2].Label|How do you keep a shop going out here?|Yes|
|Data/NPCs/Dialogue/MargueriteFirst.asset|Options[2].ReplyLines[0]|Badly, and on purpose. I stock what five families and a schoolteacher actually use, and I'd sooner be out of a thing than sat on it all winter.|Yes|
|Data/NPCs/Dialogue/MargueriteFirst.asset|Options[2].ReplyLines[1]|The boat comes Thursdays. If you want something particular, tell me Wednesday and I'll put it on the list. That is the entire ordering system, and it has never once failed me.|No / stock or destination|
|Data/NPCs/Dialogue/NedLetter.asset|FirstLines[0]|A weathered letter from your uncle Ned waits in the mailbox by the road, in a careful, salt-stained hand.|Yes|
|Data/NPCs/Dialogue/NedLetter.asset|FirstLines[1]|"If you're reading this, I've gone on ahead. I'm sorry there's no boat to leave you — my old dory's rotted past saving, and I'd not have you risk your neck in her."|Yes|
|Data/NPCs/Dialogue/NedLetter.asset|FirstLines[2]|"So I'll leave you something better than a boat: the way to earn one. Dig clams on the low-water flats. Walk the bar to Nine Mile Creek. Buy a licence, a rod, and a hull worth mending."|No / stale|
|Data/NPCs/Dialogue/NedLetter.asset|FirstLines[3]|"A boat you've bought and put right with your own hands is worth ten that were handed to you. Mind the tide, watch the sky, and don't fish angry."|Yes|
|Data/NPCs/Dialogue/NedLetter.asset|FirstLines[4]|"There's a whole coast out there waiting. Go and meet it. — Ned"|Yes|
|Data/NPCs/Dialogue/NedLetter.asset|RepeatLines[0]|Ned's letter. "Earn your boat, then sail her home. Mind the tide, and go and meet the coast. — Ned"|No / stale|
|Data/NPCs/Dialogue/OdileMarchandFirst.asset|FirstLines[0]|Mind the edge. The seals do not like a shadow.|Yes|
|Data/NPCs/Dialogue/OdileMarchandFirst.asset|FirstLines[1]|Odile Marchand. I watch the birds from here.|Yes|
|Data/NPCs/Dialogue/OdileMarchandFirst.asset|RepeatLines[0]|Low water is when the Whelps fill up. Sit a while.|Yes|
|Data/NPCs/Dialogue/ReneFirst.asset|FirstLines[0]|Rene Chiasson. Oysters. I pick the reef by hand when the water lets me see it.|Yes|
|Data/NPCs/Dialogue/ReneFirst.asset|FirstLines[1]|A good one sits heavy in the hand, like a stone that means it. A light one you put back.|Yes|
|Data/NPCs/Dialogue/ReneFirst.asset|FirstLines[2]|Dougie snores. Put that down in your book if you're writing things down.|Yes|
|Data/NPCs/Dialogue/ReneFirst.asset|RepeatLines[0]|Low water, I'm on the reef. High water, I'm thinking about it.|Yes|
|Data/NPCs/Dialogue/RoseFirst.asset|FirstLines[0]|Rose MacIsaac. The red house — so you know which door.|Yes|
|Data/NPCs/Dialogue/RoseFirst.asset|FirstLines[1]|The whole island knew you'd landed before you had your boots off. Don't take that unkindly: a place this small has to know a thing before it can look after it.|Yes|
|Data/NPCs/Dialogue/RoseFirst.asset|FirstLines[2]|Anything you're short of, you knock. That's what a dooryard is for.|Yes|
|Data/NPCs/Dialogue/RoseFirst.asset|RepeatLines[0]|Door's where it was. Knock if you're short.|Yes|
|Data/NPCs/Dialogue/SamFirst.asset|FirstLines[0]|I'm Sam. I found a crab this big. Lucie says it was smaller, but she wasn't even looking.|Partial / timing or state|
|Data/NPCs/Dialogue/SamFirst.asset|FirstLines[1]|I'm going to have a boat with an engine. A red one.|Partial / timing or state|
|Data/NPCs/Dialogue/SamFirst.asset|FirstLines[2]|Do you have a boat? Can I see it? I won't touch anything. Probably.|Partial / timing or state|
|Data/NPCs/Dialogue/SamFirst.asset|RepeatLines[0]|Is your boat fixed yet?|Partial / timing or state|
|Data/NPCs/Dialogue/TheresaFirst.asset|FirstLines[0]|Theresa Gillis. Cream house, second step. The cannery's shut this year, so it's salt fish you'll smell on me.|Yes|
|Data/NPCs/Dialogue/TheresaFirst.asset|FirstLines[1]|Angus has the mussel beds and I have the flakes on the wharf. Between us there's supper and something to sell.|Yes|
|Data/NPCs/Dialogue/TheresaFirst.asset|FirstLines[2]|Wipe your boots if you come in. That's all I ask of anybody.|Yes|
|Data/NPCs/Dialogue/TheresaFirst.asset|RepeatLines[0]|Still on your feet? Good. The island's hard on new boots.|Yes|

## Inner voice

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Data/NPCs/InnerVoice/BigOneHooked.asset|Line|Whoa — that's a big one!|Yes|
|Data/NPCs/InnerVoice/ClamBucket.asset|Line|Take the bucket. Clams don't walk to the store on their own.|Partial / carried sale failed|
|Data/NPCs/InnerVoice/DamagedDory.asset|Line|She'd swim again. Buying her is one price. Putting her right is another.|Outside demo|
|Data/NPCs/InnerVoice/FeedingSea.asset|Line|They'll be feeding in this.|Yes|
|Data/NPCs/InnerVoice/LightKeepersHouseAnswered.asset|Line|Boots on the stair. The door opens.|Yes|
|Data/NPCs/InnerVoice/LightKeepersHouseNobodyAnswers.asset|Line|Nobody answers. Only the light turning overhead.|Yes|
|Data/NPCs/InnerVoice/LightKeepersHouseOut.asset|Line|No answer. He'll be over at the tower.|Yes|
|Data/NPCs/InnerVoice/RodOnTheSand.asset|Line|A rod, lying in the sand. No use to anyone down there.|Yes|
|Data/NPCs/InnerVoice/ShelfBagElsewhere.asset|Line|I left my bag somewhere. I'll fetch it first.|Yes|
|Data/NPCs/InnerVoice/ShelfBagFull.asset|Line|The bag's full.|Yes|
|Data/NPCs/InnerVoice/ShelfBagged.asset|Line|Paid. In the bag.|Yes|
|Data/NPCs/InnerVoice/ShelfBought.asset|Line|Paid, and put by.|Yes|
|Data/NPCs/InnerVoice/ShelfHandsFull.asset|Line|My hands are full.|Yes|
|Data/NPCs/InnerVoice/ShelfSoldOut.asset|Line|Shelf's bare. Next run, maybe.|Yes|
|Data/NPCs/InnerVoice/ShelfTooDear.asset|Line|Can't afford that.|Yes|
|Data/NPCs/InnerVoice/ShoppingPutAway.asset|Line|Shopping's put away.|Yes|
|Data/NPCs/InnerVoice/TooHungry.asset|Line|I'm too hungry.|Yes|
|Data/NPCs/InnerVoice/TooTired.asset|Line|I'm too tired.|Yes|
|Data/NPCs/InnerVoice/TooTiredAndHungry.asset|Line|I'm too tired and too hungry.|Yes|
|Data/NPCs/InnerVoice/UnlicensedCatch.asset|Line|I don't have a licence for this {name} yet.|Yes|
|Data/NPCs/InnerVoice/WhelpsCottageAnswered.asset|Line|A lamp comes on. The bolt slides back.|Yes|
|Data/NPCs/InnerVoice/WhelpsCottageNobodyAnswers.asset|Line|Nobody answers. Her light's out.|Yes|
|Data/NPCs/InnerVoice/WhelpsCottageOut.asset|Line|No answer. Her boots are gone from the step.|Yes|

## Overheard

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Data/NPCs/Conversations/FlatsTide.asset|Lines[0].Text|Tide's out further than it was yesterday.|Partial / timing or state|
|Data/NPCs/Conversations/FlatsTide.asset|Lines[1].Text|It'll go further still by the weekend. Springs.|Partial / timing or state|
|Data/NPCs/Conversations/FlatsTide.asset|Lines[2].Text|Good digging, then.|Partial / timing or state|
|Data/NPCs/Conversations/GreenDory.asset|Lines[0].Text|That dory's still sat up at the yard across the bar.|No / stale|
|Data/NPCs/Conversations/GreenDory.asset|Lines[1].Text|She'll want somebody with the patience for her.|No / stale|
|Data/NPCs/Conversations/GreenDory.asset|Lines[2].Text|And the money for her.|No / stale|
|Data/NPCs/Conversations/GreenDory.asset|Lines[3].Text|That too.|No / stale|

## Chatter

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Resources/Chatter/bait.asset|Opening.Words|Any bait?|Local flavour|
|Resources/Chatter/bait.asset|Answer.Words|Half a tub.|Local flavour|
|Resources/Chatter/band_tonight.asset|Opening.Words|Band tonight?|Local flavour|
|Resources/Chatter/band_tonight.asset|Answer.Words||Local flavour|
|Resources/Chatter/beds.asset|Opening.Words|Soft shells?|Local flavour|
|Resources/Chatter/beds.asset|Answer.Words|Down there.|Local flavour|
|Resources/Chatter/board.asset|Opening.Words|Last call!|Local flavour|
|Resources/Chatter/board.asset|Answer.Words|Just tea.|Local flavour|
|Resources/Chatter/boat.asset|Opening.Words|Your boat?|Local flavour|
|Resources/Chatter/boat.asset|Answer.Words||Local flavour|
|Resources/Chatter/catch.asset|Opening.Words|Any luck?|Local flavour|
|Resources/Chatter/catch.asset|Answer.Words||Local flavour|
|Resources/Chatter/chowder.asset|Opening.Words|More chowder?|Local flavour|
|Resources/Chatter/chowder.asset|Answer.Words|Just bread.|Local flavour|
|Resources/Chatter/clams.asset|Opening.Words|A bucket?|Local flavour|
|Resources/Chatter/clams.asset|Answer.Words|Two!|Local flavour|
|Resources/Chatter/closing.asset|Opening.Words|All done?|Local flavour|
|Resources/Chatter/closing.asset|Answer.Words|Till seven.|Local flavour|
|Resources/Chatter/cod.asset|Opening.Words||Local flavour|
|Resources/Chatter/cod.asset|Answer.Words|Good size!|Local flavour|
|Resources/Chatter/dance.asset|Opening.Words|A dance?|Local flavour|
|Resources/Chatter/dance.asset|Answer.Words||Local flavour|
|Resources/Chatter/dig.asset|Opening.Words|Deep today?|Local flavour|
|Resources/Chatter/dig.asset|Answer.Words|Elbow deep.|Local flavour|
|Resources/Chatter/dory.asset|Opening.Words||Local flavour|
|Resources/Chatter/dory.asset|Answer.Words|She's sound.|Local flavour|
|Resources/Chatter/fall.asset|Opening.Words|Geese yet?|Local flavour|
|Resources/Chatter/fall.asset|Answer.Words|Last night.|Local flavour|
|Resources/Chatter/family.asset|Opening.Words|New baby?|Local flavour|
|Resources/Chatter/family.asset|Answer.Words||Local flavour|
|Resources/Chatter/fiddle.asset|Opening.Words|Your fiddle?|Local flavour|
|Resources/Chatter/fiddle.asset|Answer.Words|Dad's.|Local flavour|
|Resources/Chatter/joke.asset|Opening.Words|Catch much?|Local flavour|
|Resources/Chatter/joke.asset|Answer.Words|My boot!|Local flavour|
|Resources/Chatter/kettle.asset|Opening.Words|Kettle on?|Local flavour|
|Resources/Chatter/kettle.asset|Answer.Words||Local flavour|
|Resources/Chatter/last_waltz.asset|Opening.Words||Local flavour|
|Resources/Chatter/last_waltz.asset|Answer.Words|One more?|Local flavour|
|Resources/Chatter/mother.asset|Opening.Words|Mum well?|Local flavour|
|Resources/Chatter/mother.asset|Answer.Words|Much better.|Local flavour|
|Resources/Chatter/post.asset|Opening.Words|Any post?|Local flavour|
|Resources/Chatter/post.asset|Answer.Words|One letter.|Local flavour|
|Resources/Chatter/price.asset|Opening.Words|How much?|Local flavour|
|Resources/Chatter/price.asset|Answer.Words|A dollar.|Local flavour|
|Resources/Chatter/quiet.asset|Opening.Words|Flat calm.|Local flavour|
|Resources/Chatter/quiet.asset|Answer.Words|Like glass.|Local flavour|
|Resources/Chatter/rope.asset|Opening.Words|New rope?|Local flavour|
|Resources/Chatter/rope.asset|Answer.Words|Spliced it.|Local flavour|
|Resources/Chatter/round.asset|Opening.Words|My turn.|Local flavour|
|Resources/Chatter/round.asset|Answer.Words||Local flavour|
|Resources/Chatter/salt.asset|Opening.Words|Any salt?|Local flavour|
|Resources/Chatter/salt.asset|Answer.Words|Back shelf.|Local flavour|
|Resources/Chatter/school.asset|Opening.Words|School out?|Local flavour|
|Resources/Chatter/school.asset|Answer.Words||Local flavour|
|Resources/Chatter/seed.asset|Opening.Words|Peas in?|Local flavour|
|Resources/Chatter/seed.asset|Answer.Words|Next week.|Local flavour|
|Resources/Chatter/story.asset|Opening.Words|That big?|Local flavour|
|Resources/Chatter/story.asset|Answer.Words|Bigger!|Local flavour|
|Resources/Chatter/supper.asset|Opening.Words|Supper?|Local flavour|
|Resources/Chatter/supper.asset|Answer.Words|Fish cakes.|Local flavour|
|Resources/Chatter/tea.asset|Opening.Words|Tea?|Local flavour|
|Resources/Chatter/tea.asset|Answer.Words||Local flavour|
|Resources/Chatter/thanks.asset|Opening.Words|Much obliged.|Local flavour|
|Resources/Chatter/thanks.asset|Answer.Words|Any time.|Local flavour|
|Resources/Chatter/tide.asset|Opening.Words|Tide yet?|Local flavour|
|Resources/Chatter/tide.asset|Answer.Words|Not long.|Local flavour|
|Resources/Chatter/time.asset|Opening.Words|Got time?|Local flavour|
|Resources/Chatter/time.asset|Answer.Words|A little.|Local flavour|
|Resources/Chatter/uncle.asset|Opening.Words|Your uncle?|Local flavour|
|Resources/Chatter/uncle.asset|Answer.Words|Still at sea.|Local flavour|
|Resources/Chatter/weather.asset|Opening.Words||Local flavour|
|Resources/Chatter/weather.asset|Answer.Words|Oilskins!|Local flavour|
|Resources/Chatter/wind.asset|Opening.Words|Blowing up.|Local flavour|
|Resources/Chatter/wind.asset|Answer.Words|Best get in.|Local flavour|
|Resources/Chatter/winter.asset|Opening.Words|Cold feet?|Local flavour|
|Resources/Chatter/winter.asset|Answer.Words|Both.|Local flavour|

## Notebook

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Data/Resources/Quests/APictureOfTheSeals.asset|Title|A picture of the seals|Yes|
|Data/Resources/Quests/APictureOfTheSeals.asset|Context|Odile, at the Whelps cottage|Yes|
|Data/Resources/Quests/APictureOfTheSeals.asset|Steps[0].Label|picture the seals on the Whelps|Yes|
|Data/Resources/Quests/APictureOfTheSeals.asset|Steps[1].Label|show it to Odile|Yes|
|Data/Resources/Quests/ARoofOfYourOwn.asset|Title|A roof of your own|No camper talk option|
|Data/Resources/Quests/ARoofOfYourOwn.asset|Context|the camper on Ginny's back lot|No camper talk option|
|Data/Resources/Quests/ARoofOfYourOwn.asset|Steps[0].Label|talk to Ginny about the lot|No camper talk option|
|Data/Resources/Quests/ARoofOfYourOwn.asset|Steps[1].Label|buy the camper|No camper talk option|
|Data/Resources/Quests/TheLetter.asset|Title|The dory he left you|No / stale|
|Data/Resources/Quests/TheLetter.asset|Context|Aunt Ginny, at the house|No / stale|
|Data/Resources/Quests/TheLetter.asset|Steps[0].Label|read the logbook he left|No / stale|
|Data/Resources/Quests/TheLetter.asset|Steps[1].Label|find Ginny up at the house|No / stale|
|Data/Resources/Quests/TheLetter.asset|Steps[2].Label|get your bearings|No / stale|

## Week facts in order, then evening

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Data/Resources/StoryGates/StPetersWeather.asset|OutsideHoursLine|Come by this evening, child. We'll talk then.|Yes|
|Data/Resources/StoryGates/StPetersWeather.asset|AllHoldNote|See Ginny at her cottage this evening.|Yes|
|Data/Resources/StoryGates/StPetersWeather.asset|DemoAfterLine|There's plenty of fishing here yet, child. Come home for supper.|Yes|
|Data/Resources/StoryGates/StPetersWeather.asset|Notes[0].TaskNote|Mend the dory at the island slip.|Partial / skips next action|
|Data/Resources/StoryGates/StPetersWeather.asset|Notes[0].SpokenHint|Finish putting that dory right, child. We're in no hurry off this island.|Partial / skips next action|
|Data/Resources/StoryGates/StPetersWeather.asset|Notes[1].TaskNote|Get a cod licence on St Peters.|Yes|
|Data/Resources/StoryGates/StPetersWeather.asset|Notes[1].SpokenHint|Get your cod licence sorted, child. Then you can keep a cod for your trouble.|Yes|
|Data/Resources/StoryGates/StPetersWeather.asset|Notes[2].TaskNote|Catch and keep a fish from the dory.|Yes|
|Data/Resources/StoryGates/StPetersWeather.asset|Notes[2].SpokenHint|Have a fish from that dory you can keep, child. You'll know her better for it.|Yes|
|Data/Resources/StoryGates/StPetersWeather.asset|Notes[3].TaskNote|Carry shellfish to the island store and sell them.|Yes|
|Data/Resources/StoryGates/StPetersWeather.asset|Notes[3].SpokenHint|Sell a clam at the store, child. You'll need your shellfish licence to keep one.|Yes|
|Data/Resources/StoryGates/StPetersWeather.asset|Notes[4].TaskNote|Settle into island life until day seven.|Partial / skips next action|
|Data/Resources/StoryGates/StPetersWeather.asset|Notes[4].SpokenHint|Stay a little yet, child. There's time to learn this shore before you take on the next.|Partial / skips next action|

## Work after repair

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Data/Resources/Arrangements/BasilLobsterArrangement.asset|PotsRowLabel|The dory's mended. Have you any work for her?|Yes|
|Data/Resources/Arrangements/BasilLobsterArrangement.asset|PotsGivenLines[0]|Mended her yourself. Good. Now listen.|Yes|
|Data/Resources/Arrangements/BasilLobsterArrangement.asset|PotsGivenLines[1]|I've a lobster licence I'll not sell, and I've not hauled a pot in years. Take these two and set them round the island. Island water only, mind.|Yes|
|Data/Resources/Arrangements/BasilLobsterArrangement.asset|PotsGivenLines[2]|What comes up in them is mine, under my name. Bring it here and I'll pay you for it. Throw back the shorts and the berried ones.|Yes|
|Data/Resources/Arrangements/BasilLobsterArrangement.asset|HandOverRowLabel|I've brought your lobster.|Yes|
|Data/Resources/Arrangements/BasilLobsterArrangement.asset|PaidLines[0]|{units} of mine, and good ones. There's ₲{payout} for your trouble.|Yes|
|Data/Resources/Arrangements/BasilLobsterArrangement.asset|NothingToHandLines[0]|I see no lobster. Bring them in the bucket, and I'll pay you for every one.|Yes|

## Mending / gifts and clues

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Data/Resources/NpcSupplies/GiftOakum.asset|RowLabel|Would you have any oakum put by?|Yes|
|Data/Resources/NpcSupplies/GiftOakum.asset|ReplyLines[0]|Oakum. Alec picked it every winter by that stove, and there's a hank still in the press.|Yes|
|Data/Resources/NpcSupplies/GiftOakum.asset|ReplyLines[1]|Here. Better in a seam than in a drawer.|Yes|
|Data/Resources/NpcSupplies/GiftOakum.asset|HandsFullLines[0]|Your hands are full. Come back with one free and it's yours.|Yes|
|Data/Resources/NpcSupplies/GiftOakum.asset|BagFullLines[0]|That bag won't take another thing. Empty it and come back.|Yes|
|Data/Resources/NpcSupplies/GiftOakum.asset|BagElsewhereLines[0]|Where's your bag got to? Fetch it and I'll fill it.|Yes|
|Data/Resources/NpcSupplies/GiftOakum.asset|AwayLines[0]|Oh, I've something at home for you, dear. Not on me, though.|Yes|
|Data/Resources/NpcSupplies/GiftOakum.asset|AwayLines[1]|Come round to my step {when}, and I'll have it ready.|Yes|
|Data/Resources/NpcSupplies/GiftPaint.asset|RowLabel|Could you spare a tin of paint for a dory?|Yes|
|Data/Resources/NpcSupplies/GiftPaint.asset|ReplyLines[0]|Paint? I've more paint than sense. The tower takes a coat every summer whether she needs it or not.|Yes|
|Data/Resources/NpcSupplies/GiftPaint.asset|ReplyLines[1]|There's a tin of linseed. Stir it well, it's been sitting.|Yes|
|Data/Resources/NpcSupplies/GiftPaint.asset|HandsFullLines[0]|Your hands are full. Come back with one free and it's yours.|Yes|
|Data/Resources/NpcSupplies/GiftPaint.asset|BagFullLines[0]|That bag won't take another thing. Empty it and come back.|Yes|
|Data/Resources/NpcSupplies/GiftPaint.asset|BagElsewhereLines[0]|Where's your bag got to? Fetch it and I'll fill it.|Yes|
|Data/Resources/NpcSupplies/GiftPaint.asset|AwayLines[0]|I have something for you, but it is back at the light.|Yes|
|Data/Resources/NpcSupplies/GiftPaint.asset|AwayLines[1]|Come out to the station {when}. If it is late, knock at the house.|Yes|
|Data/Resources/NpcSupplies/GiftPlankAndNails.asset|RowLabel|Would you have a plank and some copper nails for a dory?|Yes|
|Data/Resources/NpcSupplies/GiftPlankAndNails.asset|ReplyLines[0]|I keep a boat out here I never row any more. Watching suits me better.|Yes|
|Data/Resources/NpcSupplies/GiftPlankAndNails.asset|ReplyLines[1]|Here's a plank cut for a patch, and a packet of copper nails. Fasten her right.|Yes|
|Data/Resources/NpcSupplies/GiftPlankAndNails.asset|HandsFullLines[0]|Your hands are full. Come back with one free and it's yours.|Yes|
|Data/Resources/NpcSupplies/GiftPlankAndNails.asset|BagFullLines[0]|That bag won't take another thing. Empty it and come back.|Yes|
|Data/Resources/NpcSupplies/GiftPlankAndNails.asset|BagElsewhereLines[0]|Where's your bag got to? Fetch it and I'll fill it.|Yes|
|Data/Resources/NpcSupplies/GiftPlankAndNails.asset|AwayLines[0]|There is something at the cottage I have been keeping for you.|Yes|
|Data/Resources/NpcSupplies/GiftPlankAndNails.asset|AwayLines[1]|Call at my door {when}. The seals will keep till then.|Yes|
|Data/Resources/NpcSupplies/LadderOakum.asset|Rungs[0].Hints[0].Line|Oakum? Not on my shelf in years. The old wives picked their own by the stove, winters.|Yes|
|Data/Resources/NpcSupplies/LadderOakum.asset|Rungs[0].Hints[1].Line|Your uncle never bought oakum in his life. Some woman in the village always had a hank put by for him.|Yes|
|Data/Resources/NpcSupplies/LadderOakum.asset|Rungs[1].Hints[0].Line|Women married to fishermen keep the oakum. There's one lives on the square, I'd say.|Yes|
|Data/Resources/NpcSupplies/LadderOakum.asset|Rungs[1].Hints[1].Line|There's a house on the square still has a fisherman's things in it, just as they were left.|Yes|
|Data/Resources/NpcSupplies/LadderOakum.asset|Rungs[2].Hints[0].Line|Rose MacIsaac. The red house on the square. Her Alec fished forty years. She's on the green of an evening.|Yes|
|Data/Resources/NpcSupplies/LadderOakum.asset|Rungs[2].Hints[1].Line|Ask Rose, at the red saltbox. First thing she's on her step with her tea, and evenings on the green by the fire.|Yes|
|Data/Resources/NpcSupplies/LadderPaint.asset|Rungs[0].Hints[0].Line|Somebody on this island paints the same white thing every summer and never throws a tin out.|Yes|
|Data/Resources/NpcSupplies/LadderPaint.asset|Rungs[0].Hints[1].Line|I have the children count white things on the walk home. They always forget the biggest one.|Yes|
|Data/Resources/NpcSupplies/LadderPaint.asset|Rungs[1].Hints[0].Line|Paint? The light takes a coat every summer. Whoever keeps it would have tins to spare.|Yes|
|Data/Resources/NpcSupplies/LadderPaint.asset|Rungs[1].Hints[1].Line|Look up past the cannery on a clear night. Whoever keeps that lamp keeps paint too.|Yes|
|Data/Resources/NpcSupplies/LadderPaint.asset|Rungs[2].Hints[0].Line|The keeper at the north-east light. Up past the cannery and onto the Head. Mornings and afternoons he's at the tower door.|Yes|
|Data/Resources/NpcSupplies/LadderPaint.asset|Rungs[2].Hints[1].Line|Past the cannery there's a rise onto the Head. The keeper's at the tower door from six, out in the yard over midday, and indoors after nine.|Yes|
|Data/Resources/NpcSupplies/LadderPlank.asset|Rungs[0].Hints[0].Line|Somebody out the south side keeps a boat nobody ever sees go out. All that timber, sitting.|Yes|
|Data/Resources/NpcSupplies/LadderPlank.asset|Rungs[0].Hints[1].Line|Now and then a quiet sort comes in for tea and pencils and says nothing. Lives out by the birds, I think.|Yes|
|Data/Resources/NpcSupplies/LadderPlank.asset|Rungs[1].Hints[0].Line|Out along the cliff walk past the slip, somebody keeps a house and watches birds all day.|Yes|
|Data/Resources/NpcSupplies/LadderPlank.asset|Rungs[1].Hints[1].Line|Walk the children along the cliff walk and every one of them will tell you about the bird watcher.|Yes|
|Data/Resources/NpcSupplies/LadderPlank.asset|Rungs[2].Hints[0].Line|The cottage on the brow above the Whelps. Cliff walk, off the slip road. Early morning and afternoons they're on the doorstep; late morning and evening they're out at the bench.|Yes|
|Data/Resources/NpcSupplies/LadderPlank.asset|Rungs[2].Hints[1].Line|Over the Whelps, on the brow, there's a cottage. Take the cliff walk from the slip road. Catch them at the door after one, or before ten.|Yes|
|Data/Resources/NpcSupplies/SupplyRunStPetersDory.asset|NamingLines[0]|So you've bought her. Good. Now hear what she wants.|Yes|
|Data/Resources/NpcSupplies/SupplyRunStPetersDory.asset|NamingLines[1]|A patch plank, and copper nails to hang it. A hank of oakum for the seam. A tin of linseed paint over the lot.|Yes|
|Data/Resources/NpcSupplies/SupplyRunStPetersDory.asset|NamingLines[2]|I've none of it left. Ask about. This island keeps what it's got.|Yes|
|Data/Resources/NpcSupplies/SupplyRunStPetersDory.asset|MissingLines[0]|Plank and nails, oakum, paint. Somebody's got it put by.|Partial / can repeat spent jobs|
|Data/Resources/NpcSupplies/SupplyRunStPetersDory.asset|AllInHandLines[0]|That's the lot. Get her up on the blocks and go at it.|Partial / can repeat spent jobs|
|Data/Resources/NpcSupplies/TopicDoryMakings.asset|RowLabel|Who'd have the makings for a dory?|Yes|
|Data/Resources/NpcSupplies/TopicDoryMakings.asset|Fallbacks[0].Line|That's all I know of it. Ask round.|Yes|
|Data/Resources/NpcSupplies/TopicDoryMakings.asset|Fallbacks[1].Line|Ask somebody who stays put. I'm on the flats.|Yes|
|Data/Resources/NpcSupplies/TopicDoryMakings.asset|Fallbacks[2].Line|I've told you what I know. The children may know more.|Yes|
|Data/Resources/NpcSupplies/TopicDoryMakings.asset|Fallbacks[3].Line|That's my lot, child. Ask about.|Yes|
|Data/Resources/NpcSupplies/TopicDoryMakings.asset|Fallbacks[4].Line|I've nothing more for you, dear. Knock again if you're short.|Yes|

## Slip / sale and launch

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Data/Regions/StPetersVillage/slipmend.basils_dory.asset|LaunchLabel|Launch her|Yes|
|Data/Regions/StPetersVillage/slipmend.basils_dory.asset|WorkLine|Hold at it, and I'll {job}.|Yes|
|Data/Regions/StPetersVillage/slipmend.basils_dory.asset|PausedLine|I'll come back to her.|Yes|
|Data/Regions/StPetersVillage/slipmend.basils_dory.asset|JobDoneLine|That's done. Next I {next}.|Yes|
|Data/Regions/StPetersVillage/slipmend.basils_dory.asset|MendedLine|She's sound. Now to get her down the slip.|Yes|
|Data/Regions/StPetersVillage/slipmend.basils_dory.asset|MissingLine|I haven't the makings to {job} yet.|Yes|
|Data/Regions/StPetersVillage/slipmend.basils_dory.asset|UnaskedMissingLine|Basil would know what she wants.|Yes|
|Data/Regions/StPetersVillage/slipmend.basils_dory.asset|LaunchedLine|Down she goes. She's tied at the pier head, and she's mine to row.|Yes|
|Data/Regions/StPetersVillage/slipsale.basils_dory.asset|BuyLabel|Buy Basil's dory — {price}|Yes|
|Data/Regions/StPetersVillage/slipsale.basils_dory.asset|OwnedLabel|Look over the dory|Yes|
|Data/Regions/StPetersVillage/slipsale.basils_dory.asset|TooDearLine|Basil wants {price} for her. I haven't got that yet.|Yes|
|Data/Regions/StPetersVillage/slipsale.basils_dory.asset|BoughtLine|She's mine now. Broken, but mine.|Yes|
|Data/Regions/StPetersVillage/slipsale.basils_dory.asset|NeedsMendingLine|She wants a plank, caulking and paint before she'll swim.|Yes|

## Mending

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Data/Resources/DoryMending/Jobs/CaulkSeam.asset|DisplayName|Caulk the seam|Yes|
|Data/Resources/DoryMending/Jobs/Paint.asset|DisplayName|Paint the patch|Yes|
|Data/Resources/DoryMending/Jobs/PatchPlank.asset|DisplayName|Patch the plank|Yes|

## Store / papers

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Data/Resources/Catalog/Licenses/ClamLicense.asset|DisplayName|Shellfish Licence|Yes|
|Data/Resources/Catalog/Licenses/ClamLicense.asset|Flavor|A shellfish licence for the St Peters shore - clams off the flats, mussels and oysters picked by hand at low water - signed over the counter at the general store. The fee is small and the paperwork is one line, but no buyer on the island will weigh a bucket without it. The first licence of your life - and not the one you pay for yourself.|Partial / carried sale failed|
|Data/Resources/Catalog/Licenses/ClamLicense.asset|FeeRecoveryNote|Ginny: "Pay what you have, child. I'll cover this one licence."|Yes|
|Data/Resources/Catalog/Licenses/CodLicense.asset|DisplayName|Cod Fishing Licence|Yes|
|Data/Resources/Catalog/Licenses/CodLicense.asset|Flavor|Signs you off to take cod on rod and line. Written over the counter at LeBlanc's on St Peters, or by the Nine Mile Creek harbourmaster - the same paper either way.|Partial / other seller closed|

## Store / tools

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Data/Resources/Catalog/Gear/ClamBucket.asset|DisplayName|Clam Bucket|Partial / carried sale failed|
|Data/Resources/Catalog/Gear/ClamBucket.asset|Flavor|A galvanised bucket for the flats. Twenty clams to a load, carried home by hand until you have a boat to carry them.|Partial / carried sale failed|
|Data/Resources/Catalog/Gear/Rod.asset|DisplayName|Fishing Rod|Yes|
|Data/Resources/Catalog/Gear/Rod.asset|Flavor|A proper rod and reel - the step up from a hand-line. Fishes cod once you hold the cod licence.|Yes|
|Data/Resources/Catalog/Gear/Shovel.asset|DisplayName|Clam Shovel|Yes|
|Data/Resources/Catalog/Gear/Shovel.asset|Flavor|For digging soft-shell clams out of the bared flats at low water.|Yes|

## Prompts

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Code/Fishing/ClamDig.cs|567|Dig|Yes|
|Code/Fishing/DevFishingInput.cs|78|"No casting from the helm — " + KeyNames.Interact + " to step back on deck, then cast.";|Yes|
|Code/Fishing/DevFishingInput.cs|82|"Pick up a rod first with " + KeyNames.Interact + " — then hold " + KeyNames.LeftMouse + " or " + KeyNames.Space + " and flick to cast.";|Yes|
|Code/Fishing/FishingStrings.cs|PailFull|The bucket's full — Marguerite at LeBlanc's store will buy them.|Partial / carried sale failed|
|Code/Fishing/FishingStrings.cs|HoldFull|The hold's full — there's no room to stow another fish.|Yes|
|Code/Fishing/FishingStrings.cs|LandedNoRoom|The hold's full — nowhere to stow it, so it went back over the side.|Yes|
|Code/Fishing/FishingStrings.cs|StruckTooSoon|Struck too soon.|Yes|
|Code/Fishing/FishingStrings.cs|SpatIt|She spat it.|Yes|
|Code/Fishing/FishingStrings.cs|ThrewTheHook|Held her too hard — she threw the hook.|Yes|
|Code/Fishing/FishingStrings.cs|NothingBiting|Nothing biting here.|Yes|
|Code/Fishing/FishingStrings.cs|ProtectedReleasedUnnamed|That one's protected — noted, and back she goes.|Yes|
|Code/Player/BucketStrings.cs|Full|The bucket's full — Marguerite at LeBlanc's store will buy them.|Partial / carried sale failed|
|Code/Player/CarriableBucket.cs|BucketWord|bucket|Yes|
|Code/Player/CarriableBucket.cs|529|Pick up the bucket|Yes|
|Code/Player/CarriableBucket.cs|538|Pick up the {_word}|Yes|
|Code/Player/CarriableShoppingBag.cs|PutAwayLabel|Put the shopping away|Yes|
|Code/Player/CarriableShoppingBag.cs|SetDownLabel|Set the bag down|Yes|
|Code/Player/CarriableShoppingBag.cs|PickUpLabel|Pick up the bag|Yes|
|Code/Player/CarriableTool.cs|297|Pick up the |Yes|
|Code/Player/ControlStrings.cs|Board|Climb aboard|Yes|
|Code/Player/ControlStrings.cs|TakeHelm|Take the helm|Yes|
|Code/Player/ControlStrings.cs|LeaveHelm|Leave the helm|Yes|
|Code/Player/ControlStrings.cs|Dock|Step onto the dock|Yes|
|Code/Player/ControlStrings.cs|StepAshore|Step ashore|Yes|
|Code/Player/ControlStrings.cs|GetOut|Get out|Yes|
|Code/Player/ControlStrings.cs|StepOntoWashboard|Step onto the washboard|Yes|
|Code/Player/ControlStrings.cs|GoOverTheSide|Go over the side|Yes|
|Code/Player/ControlStrings.cs|BackOnDeck|Back on deck|Yes|
|Code/Player/ControlStrings.cs|BoatNeedsRepairs|She needs repairs before she'll sail|Yes|
|Code/Player/ControlStrings.cs|FindTheLadder|Find the ladder|Yes|
|Code/Player/ControlStrings.cs|NoWayUpFromTheWater|Too high to climb — board her from a wharf|Yes|
|Code/Player/SleepChooser.cs|114|Sleep {HoursText(e.Hours)}, till about {ClockText(e.WakeSeconds, secondsPerDay)}?  |Yes|
|Code/UI/HudStrings.cs|TideRisingArrow|▲|Yes|
|Code/UI/HudStrings.cs|TideFallingArrow|▼|Yes|
|Code/UI/HudStrings.cs|FishingAtHelm|No fishing at the helm — E to the deck.|Yes|
|Code/UI/HudStrings.cs|TideTableNowMarker|◀ now|Yes|
|Code/UI/HudStrings.cs|TideTableTitle|Tide table|Yes|
|Code/UI/HudStrings.cs|TideTableNowLabel|Now|Yes|
|Code/UI/HudStrings.cs|TideTableClose|Close|Yes|
|Code/UI/HudStrings.cs|TideTableNoTurnsToday|(no turn this day)|Yes|
|Code/UI/HudStrings.cs|TideTableNoTurn|No turn found within a tidal period.|Yes|
|Code/UI/HudStrings.cs|TideTableUnavailable|No tide to read here yet.|Yes|
|Code/UI/Shell/ShellStrings.cs|ConfirmNewGameNo|Keep my harbour|Yes|
|Code/UI/Shell/ShellStrings.cs|DemoEndSaved|Your island week is saved. Come back and fish whenever you like.|Yes|
|Code/World/InteriorBed.cs|142|Sleep|Yes|
|Code/World/InteriorStair.cs|114|Go up / Go down|Yes|
|Code/World/WorldStrings.cs|ContinueHint|E ▸|Yes|
|Code/World/WorldStrings.cs|CloseConversationOption|See you later.|Yes|
|Code/World/WorldStrings.cs|TalkVerb|Talk|Yes|
|Code/World/WorldStrings.cs|ReadVerb|Read|Yes|
|Code/World/WorldStrings.cs|GiveVerb|Give|Yes|
|Code/World/WorldStrings.cs|GiveRowCountFormat|{0} ({1})|Yes|

## Tasks

|Speaker or source|When / field|Words|True?|
|---|---|---|---|
|Code/World/WorldStrings.cs|OnboardTalkGinny|Find Aunt Ginny on the island and press E — she'll set you straight.|Yes|
|Code/World/WorldStrings.cs|OnboardDigClams|Tab shows the tide table. First buy the Shellfish Licence at LeBlanc's (Ginny fronted the fee), then dig clams on the bared flats at low water (E by a hole).|Partial / timing or state|
|Code/World/WorldStrings.cs|OnboardCrossBar|Walk the bared sandbar east to Nine Mile Creek before the tide floods it back.|Outside demo|
|Code/World/WorldStrings.cs|OnboardBuyLicence|At Nine Mile Creek: sell your clams, then buy a COD LICENCE to fish.|No / stale|
|Code/World/WorldStrings.cs|OnboardBuyRod|Buy a fishing ROD from the shop — then you can hand-line cod.|Partial / timing or state|
|Code/World/WorldStrings.cs|OnboardBuyDory|Save up, then BUY the damaged dory at the Nine Mile Creek shipwright.|No / stale|
|Code/World/WorldStrings.cs|OnboardRepairDory|She's yours but broken — pay the shipwright to REPAIR her.|No / stale|
|Code/World/WorldStrings.cs|OnboardSailHome|Seaworthy at last — sail your dory home to Coddle Cove.|No / stale|
|Code/World/WorldStrings.cs|OnboardDone|You earned her, plank and rope. Fair winds, skipper!|Yes|
## Regression checks for the island route

Use the shipped StPetersWeather gate, IslandWeek rules and the dialogue and supply assets. Run StoryGateTests in EditMode and StoryGatePlayTests with and without graphics, alongside FirstWeekTextGuardTests and the conversation, Notebook and content validation suites. Check these transitions in the game too.

1. Read the letter twice. Buy the shellfish paper before returning to Ginny. The reminder to sign should disappear.
2. Dig before selling. The next note names Marguerite. Selling advances to the cod paper even without a new catch.
3. Buy the boat, speak to Basil, then collect a later gift early. The note should follow the next unfinished job, skipping requests for supplies already held. Reload after a job to check spent stock.
4. Launch. The first fish note should appear immediately. Once the other facts hold, take the pots after the forecast and check that only the music and visit remain.
5. Return on day seven before supper, then during the evening window. The first visit acknowledges the repair. The second gives the demo word. The task stays gone on Continue.
