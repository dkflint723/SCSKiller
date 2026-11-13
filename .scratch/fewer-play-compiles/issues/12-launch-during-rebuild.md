# What a launch during a driver-update rebuild should do

Type: grilling
Status: open
Blocked by:

## Question

After a driver update the app rebuilds games one at a time in alphabetical order (70 minutes here for 7 games), and a game launched before its turn starts on an empty cache with no warning at launch. Which change, if any, belongs in the spec: compile the last-played games first, warn at launch, let the toast skip or defer a game you're about to play, or leave it as is?
