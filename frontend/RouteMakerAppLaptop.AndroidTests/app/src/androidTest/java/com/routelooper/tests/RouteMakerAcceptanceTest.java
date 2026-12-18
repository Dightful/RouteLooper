package com.routelooper.tests;
import androidx.test.ext.junit.runners.AndroidJUnit4;
import androidx.test.espresso.Espresso;
import org.junit.Test;
import org.junit.runner.RunWith;
import static androidx.test.espresso.assertion.ViewAssertions.matches;
import static androidx.test.espresso.matcher.ViewMatchers.isDisplayed;
import static androidx.test.espresso.matcher.ViewMatchers.withText;
@RunWith(AndroidJUnit4.class)
public class RouteMakerAcceptanceTest {
    @Test public void generate_action_is_visible_on_route_screen() {
        Espresso.onView(withText("Generate")).check(matches(isDisplayed()));
    }
}
