from anthropic.types import Message


def text_of(response: Message) -> str:
    """A response is a list of blocks.

    A thinking block can come before the text, so pick blocks by type,
    never by position.
    """
    return "".join(block.text for block in response.content if block.type == "text")
