document.querySelectorAll("[data-quiz]").forEach((quiz) => {
  const options = Array.from(quiz.querySelectorAll(".quiz-option"));
  const feedback = quiz.querySelector(".quiz-feedback");
  const explanation = quiz.dataset.explanation || "";

  options.forEach((option) => {
    option.addEventListener("click", () => {
      const isCorrect = option.dataset.correct === "true";

      options.forEach((candidate) => {
        candidate.disabled = true;
        if (candidate.dataset.correct === "true") {
          candidate.classList.add("is-correct");
        }
      });

      if (!isCorrect) {
        option.classList.add("is-wrong");
      }

      feedback.textContent = (isCorrect ? "Correct. " : "Not quite. ") + explanation;
      feedback.classList.add(isCorrect ? "is-correct" : "is-wrong");
      feedback.hidden = false;
    });
  });
});
